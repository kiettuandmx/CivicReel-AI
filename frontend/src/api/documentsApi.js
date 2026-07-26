const apiBaseUrl = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5289'

export class ApiError extends Error {
  constructor(message, code, status) {
    super(message)
    this.name = 'ApiError'
    this.code = code
    this.status = status
  }
}

async function request(path, options) {
  const response = await fetch(`${apiBaseUrl}${path}`, options)
  const payload = await response.json().catch(() => null)

  if (!response.ok) {
    throw new ApiError(
      payload?.detail ?? 'Không thể kết nối với hệ thống phân tích.',
      payload?.code ?? 'request_failed',
      response.status,
    )
  }

  return payload
}

export function analyzeDocument(file) {
  const body = new FormData()
  body.append('file', file)
  return request('/api/documents/analyze', {
    method: 'POST',
    body,
  })
}

export function confirmAnalysis(documentId, analysis) {
  return request(`/api/documents/${documentId}/confirmation`, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(analysis),
  })
}
