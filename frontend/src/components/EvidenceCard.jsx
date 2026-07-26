export default function EvidenceCard({ evidence }) {
  return (
    <article className="evidence-card">
      <p className="evidence-page">Trang {evidence.page}</p>
      <blockquote>{evidence.quote}</blockquote>
      <p className="evidence-support">
        Hỗ trợ: {evidence.supports.join(', ')}
      </p>
      {evidence.reason && <p>{evidence.reason}</p>}
    </article>
  )
}
