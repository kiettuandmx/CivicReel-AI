import { render, screen } from '@testing-library/react'
import ProcessingStep from './ProcessingStep'

it('shows the real synchronous processing state', () => {
  render(<ProcessingStep />)
  expect(screen.getByRole('heading', { name: /đang phân tích tài liệu/i }))
    .toBeInTheDocument()
  expect(screen.getByText('Kiểm tra tài liệu')).toBeInTheDocument()
  expect(screen.getByText('Trích xuất văn bản')).toBeInTheDocument()
  expect(screen.getByText('Làm sạch kỹ thuật')).toBeInTheDocument()
  expect(screen.getByText('Phân tích nội dung')).toBeInTheDocument()
})
