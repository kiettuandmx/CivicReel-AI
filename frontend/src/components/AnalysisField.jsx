export default function AnalysisField({
  config,
  value,
  error,
  confirmed,
  onChange,
}) {
  const errorId = `${config.key}-error`
  return (
    <div className={`analysis-field ${config.tintClass}`}>
      <label htmlFor={config.key}>
        {config.label}
        {!config.required && <span> — không bắt buộc</span>}
      </label>
      <textarea id={config.key} value={value} readOnly={confirmed}
        aria-invalid={Boolean(error)}
        aria-describedby={error ? errorId : undefined}
        onChange={(event) => onChange(config.key, event.target.value)} />
      {error && <p id={errorId} className="error-message">{error}</p>}
    </div>
  )
}
