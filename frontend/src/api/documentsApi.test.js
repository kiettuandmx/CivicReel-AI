import { afterEach, describe, expect, it, vi } from 'vitest'
import { analyzeDocument, confirmAnalysis } from './documentsApi'

describe('documentsApi', () => {
  afterEach(() => {
    vi.unstubAllGlobals()
  })

  it('uploads the PDF as FormData without forcing a content type', async () => {
    const fetchMock = vi.fn().mockResolvedValue({
      ok: true,
      json: () => Promise.resolve({ documentId: 'doc-1', analysis: {} }),
    })
    vi.stubGlobal('fetch', fetchMock)
    const file = new File(['pdf'], 'notice.pdf', { type: 'application/pdf' })

    await analyzeDocument(file)

    const [, options] = fetchMock.mock.calls[0]
    expect(options.method).toBe('POST')
    expect(options.body).toBeInstanceOf(FormData)
    expect(options.body.get('file')).toBe(file)
    expect(options.headers).toBeUndefined()
  })

  it('sends edited analysis to the confirmation endpoint', async () => {
    const fetchMock = vi.fn().mockResolvedValue({
      ok: true,
      json: () => Promise.resolve({ documentId: 'doc-1', analysis: {} }),
    })
    vi.stubGlobal('fetch', fetchMock)
    const analysis = { topic: 'Đã sửa' }

    await confirmAnalysis('doc-1', analysis)

    const [url, options] = fetchMock.mock.calls[0]
    expect(url).toContain('/api/documents/doc-1/confirmation')
    expect(options.method).toBe('PUT')
    expect(options.headers).toEqual({ 'Content-Type': 'application/json' })
    expect(JSON.parse(options.body)).toEqual(analysis)
  })

  it('uses the ProblemDetails message when the backend rejects a request', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue({
      ok: false,
      status: 422,
      json: () => Promise.resolve({
        code: 'pdf_has_no_text',
        detail: 'PDF không có lớp chữ.',
      }),
    }))

    await expect(analyzeDocument(new File(['pdf'], 'scan.pdf')))
      .rejects.toMatchObject({
        code: 'pdf_has_no_text',
        message: 'PDF không có lớp chữ.',
      })
  })
})
