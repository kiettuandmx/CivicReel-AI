export default function ActionButtons({
  confirmed,
  confirming,
  onConfirm,
  onReset,
}) {
  return (
    <div className="action-buttons">
      <button type="button" className="button-secondary" onClick={onReset}>
        Chọn tài liệu khác
      </button>
      {confirmed ? (
        <span>Đã lưu kết quả xác nhận</span>
      ) : (
        <button type="button" onClick={onConfirm} disabled={confirming}>
          {confirming ? 'Đang lưu...' : 'Xác nhận kết quả'}
        </button>
      )}
    </div>
  )
}
