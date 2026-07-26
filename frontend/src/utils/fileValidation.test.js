import { describe, expect, it } from 'vitest'
import { formatFileSize, validatePdfFile } from './fileValidation'

describe('validatePdfFile', () => {
  it('accepts a PDF with a compatible MIME type', () => {
    const file = new File(['pdf'], 'ke-hoach.pdf', {
      type: 'application/pdf',
    })

    expect(validatePdfFile(file)).toBe('')
  })

  it('accepts a PDF when the browser supplies no MIME type', () => {
    const file = new File(['pdf'], 'ke-hoach.PDF', { type: '' })

    expect(validatePdfFile(file)).toBe('')
  })

  it('rejects a file without a PDF extension', () => {
    const file = new File(['text'], 'ke-hoach.docx', {
      type: 'application/vnd.openxmlformats-officedocument.wordprocessingml.document',
    })

    expect(validatePdfFile(file)).toMatch(/chỉ hỗ trợ file pdf/i)
  })

  it('rejects an incompatible MIME type', () => {
    const file = new File(['image'], 'anh.pdf', { type: 'image/png' })

    expect(validatePdfFile(file)).toMatch(/không đúng định dạng pdf/i)
  })
})

describe('formatFileSize', () => {
  it('formats bytes as a readable size', () => {
    expect(formatFileSize(1536)).toBe('1.5 KB')
  })
})
