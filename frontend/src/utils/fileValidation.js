export function validatePdfFile(file) {
  if (!file) {
    return 'Vui lòng chọn một file PDF.'
  }

  if (!file.name.toLowerCase().endsWith('.pdf')) {
    return 'Hệ thống hiện chỉ hỗ trợ file PDF.'
  }

  if (file.type && file.type !== 'application/pdf') {
    return 'File đã chọn không đúng định dạng PDF.'
  }

  return ''
}

export function formatFileSize(bytes) {
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`
}
