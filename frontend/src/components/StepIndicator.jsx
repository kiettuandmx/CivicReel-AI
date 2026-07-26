const steps = ['Tải PDF', 'Phân tích', 'Xác nhận']

export default function StepIndicator({ currentStep }) {
  return (
    <ol className="step-indicator" aria-label="Tiến trình phân tích">
      {steps.map((label, index) => {
        const number = index + 1
        return (
          <li
            key={label}
            className={number === currentStep ? 'is-current' : ''}
            aria-current={number === currentStep ? 'step' : undefined}
          >
            {number}. {label}
          </li>
        )
      })}
    </ol>
  )
}
