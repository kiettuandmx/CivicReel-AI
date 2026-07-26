import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import App from './App'

const apiAnalysis = {
  topic: 'An toàn giao thông',
  objective: 'Giảm vi phạm',
  primaryAudience: 'Người đi xe máy',
  secondaryAudience: 'Gia đình',
  coreMessage: 'Không lái xe sau khi uống rượu bia',
  callToAction: 'Tuân thủ quy định',
  mandatoryInformation: ['Nghị định 100'],
  unclearOrMissingInformation: [],
  evidence: [{
    field: 'coreMessage',
    pageNumber: 1,
    quote: 'Không lái xe sau khi uống rượu bia.',
    reason: 'Căn cứ trực tiếp',
  }],
}

function jsonResponse(payload, ok = true) {
  return { ok, status: ok ? 200 : 422, json: () => Promise.resolve(payload) }
}

function selectPdfAndAnalyze() {
  const file = new File(['pdf'], 'tuyen-truyen.pdf', {
    type: 'application/pdf',
  })
  fireEvent.change(screen.getByLabelText(/chọn file pdf/i), {
    target: { files: [file] },
  })
  fireEvent.click(screen.getByRole('button', { name: /bắt đầu phân tích/i }))
}

describe('App real API flow', () => {
  afterEach(() => vi.unstubAllGlobals())

  it('shows processing until the upload request resolves', async () => {
    let resolveRequest
    vi.stubGlobal('fetch', vi.fn(() => new Promise((resolve) => {
      resolveRequest = resolve
    })))
    render(<App />)

    selectPdfAndAnalyze()
    expect(screen.getByRole('heading', { name: /đang phân tích tài liệu/i }))
      .toBeInTheDocument()

    resolveRequest(jsonResponse({
      documentId: 'doc-1',
      originalFileName: 'tuyen-truyen.pdf',
      pageCount: 1,
      analysis: apiAnalysis,
    }))

    expect(await screen.findByRole('heading', {
      name: /xem và xác nhận kết quả/i,
    })).toBeInTheDocument()
    expect(screen.getByDisplayValue('An toàn giao thông')).toBeInTheDocument()
    expect(screen.getByText(/không lái xe sau khi uống rượu bia\./i))
      .toBeInTheDocument()
  })

  it('returns to upload and shows a backend error', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(jsonResponse({
      code: 'pdf_has_no_text',
      detail: 'PDF không có lớp chữ.',
    }, false)))
    render(<App />)

    selectPdfAndAnalyze()

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'PDF không có lớp chữ.',
    )
    expect(screen.getByRole('heading', { name: /tải tài liệu/i }))
      .toBeInTheDocument()
  })

  it('becomes read-only only after confirmation succeeds', async () => {
    let resolveConfirmation
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(jsonResponse({
        documentId: 'doc-1',
        pageCount: 1,
        analysis: apiAnalysis,
      }))
      .mockImplementationOnce(() => new Promise((resolve) => {
        resolveConfirmation = resolve
      }))
    vi.stubGlobal('fetch', fetchMock)
    render(<App />)
    selectPdfAndAnalyze()
    const topic = await screen.findByLabelText(/chủ đề tuyên truyền/i)

    fireEvent.change(topic, { target: { value: 'Chủ đề đã sửa' } })
    fireEvent.click(screen.getByRole('button', { name: /xác nhận kết quả/i }))
    expect(topic).not.toHaveAttribute('readonly')
    expect(screen.getByRole('button', { name: /đang lưu/i })).toBeDisabled()

    resolveConfirmation(jsonResponse({
      documentId: 'doc-1',
      analysis: { ...apiAnalysis, topic: 'Chủ đề đã sửa' },
    }))

    await waitFor(() => expect(topic).toHaveAttribute('readonly'))
    expect(screen.getByText('ĐÃ XÁC NHẬN')).toBeInTheDocument()
  })
})
