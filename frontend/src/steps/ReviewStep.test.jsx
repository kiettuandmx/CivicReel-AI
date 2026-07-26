import { fireEvent, render, screen } from '@testing-library/react'
import { vi } from 'vitest'
import ReviewStep from './ReviewStep'

const analysis = {
  topic: 'Chủ đề',
  objective: 'Mục tiêu',
  primaryAudience: 'Đối tượng chính',
  secondaryAudience: 'Đối tượng phụ',
  coreMessage: 'Thông điệp',
  callToAction: 'Hành động',
  mandatoryInformation: 'Thông tin giữ nguyên',
  unclearInformation: '',
  evidence: [{
    id: 'evidence-1',
    page: 2,
    quote: 'Trích dẫn tài liệu',
    supports: ['coreMessage'],
    reason: 'Căn cứ',
  }],
}

function renderReview(overrides = {}) {
  const props = {
    analysis,
    errors: {},
    submitError: '',
    confirming: false,
    confirmed: false,
    onFieldChange: vi.fn(),
    onConfirm: vi.fn(),
    onReset: vi.fn(),
    ...overrides,
  }
  render(<ReviewStep {...props} />)
  return props
}

it('renders analysis categories and page evidence', () => {
  renderReview()
  expect(screen.getByLabelText(/chủ đề tuyên truyền/i)).toHaveValue('Chủ đề')
  expect(screen.getByText('Trang 2')).toBeInTheDocument()
  expect(screen.getByText('Trích dẫn tài liệu')).toBeInTheDocument()
})

it('reports an edited value to the parent', () => {
  const props = renderReview()
  fireEvent.change(screen.getByLabelText(/chủ đề tuyên truyền/i), {
    target: { value: 'Đã sửa' },
  })
  expect(props.onFieldChange).toHaveBeenCalledWith('topic', 'Đã sửa')
})
