import ActionButtons from '../components/ActionButtons'
import AnalysisField from '../components/AnalysisField'
import EvidenceCard from '../components/EvidenceCard'
import { analysisFields } from '../data/mockAnalysis'

export default function ReviewStep({
  analysis,
  errors,
  submitError,
  confirming,
  confirmed,
  onFieldChange,
  onConfirm,
  onReset,
}) {
  return (
    <section aria-labelledby="review-title">
      <p className="step-count">Bước 3 / 3</p>
      <div className="review-heading">
        <h1 id="review-title">Xem và xác nhận kết quả</h1>
        <span className="sticker">
          {confirmed ? 'ĐÃ XÁC NHẬN' : 'AI GỢI Ý'}
        </span>
      </div>
      <div className="review-layout">
        <aside aria-labelledby="evidence-title">
          <h2 id="evidence-title">Bằng chứng từ tài liệu</h2>
          {analysis.evidence.map((evidence) => (
            <EvidenceCard key={evidence.id} evidence={evidence} />
          ))}
        </aside>
        <form onSubmit={(event) => event.preventDefault()} noValidate>
          <h2>Kết quả phân tích</h2>
          {analysisFields.map((config) => (
            <AnalysisField key={config.key} config={config}
              value={analysis[config.key]} error={errors[config.key]}
              confirmed={confirmed} onChange={onFieldChange} />
          ))}
          <ActionButtons confirmed={confirmed} confirming={confirming}
            onConfirm={onConfirm} onReset={onReset} />
          {submitError && <p role="alert">{submitError}</p>}
        </form>
      </div>
    </section>
  )
}
