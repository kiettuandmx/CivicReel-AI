const stages = [
  'Kiểm tra tài liệu',
  'Trích xuất văn bản',
  'Làm sạch kỹ thuật',
  'Phân tích nội dung',
]

export default function ProcessingStep() {
  return (
    <section aria-labelledby="processing-title">
      <p className="step-count">Bước 2 / 3</p>
      <h1 id="processing-title">Đang phân tích tài liệu</h1>
      <p role="note">
        Vui lòng giữ trang này mở trong khi hệ thống xử lý PDF.
      </p>
      <ol className="processing-list">
        {stages.map((stage) => (
          <li key={stage}>
            <span>{stage}</span>
            <strong>Đang xử lý</strong>
          </li>
        ))}
      </ol>
    </section>
  )
}
