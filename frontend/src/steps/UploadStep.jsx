import { formatFileSize } from '../utils/fileValidation'

export default function UploadStep({ file, error, onFileSelect, onContinue }) {
  function handleDrop(event) {
    event.preventDefault()
    onFileSelect(event.dataTransfer.files[0] ?? null)
  }

  return (
    <section aria-labelledby="upload-title">
      <p className="step-count">Bước 1 / 3</p>
      <h1 id="upload-title">Tải tài liệu tuyên truyền</h1>
      <p>Chọn một PDF có lớp chữ, tối đa 20 MB và 50 trang.</p>
      <div className="upload-zone"
        onDragOver={(event) => event.preventDefault()} onDrop={handleDrop}>
        <label htmlFor="pdf-file">Chọn file PDF</label>
        <input id="pdf-file" type="file" accept=".pdf,application/pdf"
          onChange={(event) => onFileSelect(event.target.files[0] ?? null)} />
        <p>Hoặc kéo và thả một file PDF vào vùng này.</p>
      </div>
      {error && <p role="alert" className="error-message">{error}</p>}
      {file && (
        <div className="file-summary" aria-label="File đã chọn">
          <span className="sticker">PDF</span>
          <strong>{file.name}</strong>
          <span>{formatFileSize(file.size)}</span>
        </div>
      )}
      <button type="button" disabled={!file || Boolean(error)}
        onClick={onContinue}>
        Bắt đầu phân tích
      </button>
    </section>
  )
}
