import { fireEvent, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { vi } from 'vitest'
import UploadStep from './UploadStep'

describe('UploadStep', () => {
  it('passes a selected PDF to the parent', async () => {
    const user = userEvent.setup()
    const onFileSelect = vi.fn()
    const file = new File(['pdf'], 'tuyen-truyen.pdf', {
      type: 'application/pdf',
    })

    render(
      <UploadStep
        file={null}
        error=""
        onFileSelect={onFileSelect}
        onContinue={() => {}}
      />,
    )

    await user.upload(screen.getByLabelText(/chọn file pdf/i), file)

    expect(onFileSelect).toHaveBeenCalledWith(file)
  })

  it('passes a dropped PDF to the parent', () => {
    const onFileSelect = vi.fn()
    const file = new File(['pdf'], 'tuyen-truyen.pdf', {
      type: 'application/pdf',
    })

    render(
      <UploadStep
        file={null}
        error=""
        onFileSelect={onFileSelect}
        onContinue={() => {}}
      />,
    )

    fireEvent.drop(screen.getByText(/hoặc kéo và thả/i).parentElement, {
      dataTransfer: { files: [file] },
    })

    expect(onFileSelect).toHaveBeenCalledWith(file)
  })

  it('shows selected file metadata and enables continue', () => {
    const file = new File(['1234'], 'tuyen-truyen.pdf', {
      type: 'application/pdf',
    })

    render(
      <UploadStep
        file={file}
        error=""
        onFileSelect={() => {}}
        onContinue={() => {}}
      />,
    )

    expect(screen.getByText('tuyen-truyen.pdf')).toBeInTheDocument()
    expect(
      screen.getByRole('button', { name: /bắt đầu phân tích/i }),
    ).toBeEnabled()
  })

  it('announces a validation error', () => {
    render(
      <UploadStep
        file={null}
        error="Hệ thống hiện chỉ hỗ trợ file PDF."
        onFileSelect={() => {}}
        onContinue={() => {}}
      />,
    )

    expect(screen.getByRole('alert')).toHaveTextContent(/chỉ hỗ trợ file pdf/i)
  })
})
