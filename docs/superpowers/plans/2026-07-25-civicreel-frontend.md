# CivicReel AI Frontend Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a frontend-only React prototype that lets a user select a PDF, view simulated processing, edit mock AI analysis results with page evidence, and confirm the result.

**Architecture:** Use a single-page, three-step wizard owned by `App`. Keep file validation in a pure utility, screen behavior in focused step components, shared analysis presentation in small components, and all visual rules in one plain CSS file. Store all state in React memory and perform no network or PDF-content operations.

**Tech Stack:** React, Vite, JavaScript/JSX, plain CSS, Vitest, jsdom, React Testing Library, Testing Library User Event.

## Global Constraints

- Work only in `frontend/`; do not modify the existing ASP.NET Core backend.
- Accept only one local PDF and never upload it or read its contents.
- Use mock analysis data and label simulated processing honestly.
- Do not add a router, UI library, CSS framework, global state library, or form library.
- Preserve the three distinct stages: upload, simulated processing, and review/confirmation.
- Keep evidence as page-numbered excerpts; do not embed a PDF viewer.
- Keep the Dell 1996 influence visual only; do not copy Dell branding, products, sales copy, phone numbers, store features, or seals.
- Do not add authentication, document history, OCR, backend integration, database persistence, or any video/audio-generation feature.
- Implement one task at a time and run its specified tests before continuing.
- `C:\workspace\CivicReelAI` is not currently a Git repository. The commit commands below must only be run after the user initializes Git or explicitly authorizes initialization.

---

## Planned File Structure

```text
frontend/
├── index.html
├── package.json
├── vite.config.js
└── src/
    ├── App.jsx
    ├── App.test.jsx
    ├── main.jsx
    ├── styles.css
    ├── components/
    │   ├── ActionButtons.jsx
    │   ├── AnalysisField.jsx
    │   ├── EvidenceCard.jsx
    │   └── StepIndicator.jsx
    ├── data/
    │   └── mockAnalysis.js
    ├── steps/
    │   ├── ProcessingStep.jsx
    │   ├── ProcessingStep.test.jsx
    │   ├── ReviewStep.jsx
    │   ├── ReviewStep.test.jsx
    │   ├── UploadStep.jsx
    │   └── UploadStep.test.jsx
    ├── test/
    │   └── setup.js
    └── utils/
        ├── fileValidation.js
        └── fileValidation.test.js
```

File responsibilities:

- `App.jsx`: owns wizard, file, analysis, validation, and confirmation state.
- `fileValidation.js`: pure PDF filename and MIME validation.
- `mockAnalysis.js`: presentation-only analysis fixture and field metadata.
- `UploadStep.jsx`: file selection, drag/drop, inline error, and selected metadata.
- `ProcessingStep.jsx`: deterministic visual sequence with a completion callback.
- `ReviewStep.jsx`: evidence, editable fields, validation messages, and confirmed state.
- `StepIndicator.jsx`: accessible three-step progress navigation display.
- `EvidenceCard.jsx`: one page-numbered evidence excerpt.
- `AnalysisField.jsx`: one labeled textarea with error/read-only handling.
- `ActionButtons.jsx`: review confirmation, edit-again, and reset actions.
- `styles.css`: design tokens, retro visual system, layout, focus, error, and responsive rules.

---

### Task 1: Bootstrap the React Application and Test Harness

**Files:**
- Create: `frontend/package.json`
- Create: `frontend/index.html`
- Create: `frontend/vite.config.js`
- Create: `frontend/src/main.jsx`
- Create: `frontend/src/App.jsx`
- Create: `frontend/src/App.test.jsx`
- Create: `frontend/src/styles.css`
- Create: `frontend/src/test/setup.js`

**Interfaces:**
- Consumes: No application interfaces.
- Produces: default `App` component and working `npm test`, `npm run dev`, and `npm run build` commands.

- [ ] **Step 1: Scaffold React with Vite and install test dependencies**

Run from `frontend/`:

```powershell
npm create vite@latest . -- --template react
npm install
npm install --save-dev vitest jsdom @testing-library/react @testing-library/jest-dom @testing-library/user-event
```

Keep the scaffold in JavaScript. Do not select TypeScript or another framework.

- [ ] **Step 2: Configure Vitest**

Replace `frontend/vite.config.js` with:

```js
import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  test: {
    environment: 'jsdom',
    globals: true,
    setupFiles: './src/test/setup.js',
  },
})
```

Add these scripts to `frontend/package.json` without removing Vite's existing scripts:

```json
{
  "scripts": {
    "test": "vitest run",
    "test:watch": "vitest"
  }
}
```

Create `frontend/src/test/setup.js`:

```js
import '@testing-library/jest-dom/vitest'
```

- [ ] **Step 3: Write the failing application smoke test**

Create `frontend/src/App.test.jsx`:

```jsx
import { render, screen } from '@testing-library/react'
import App from './App'

describe('App', () => {
  it('opens on the PDF upload step', () => {
    render(<App />)

    expect(
      screen.getByRole('heading', { name: /tải tài liệu tuyên truyền/i }),
    ).toBeInTheDocument()
    expect(screen.getByText(/bước 1 \/ 3/i)).toBeInTheDocument()
  })
})
```

- [ ] **Step 4: Run the smoke test and verify that it fails**

Run:

```powershell
npm test -- src/App.test.jsx
```

Expected: FAIL because the scaffolded `App` does not render the CivicReel AI upload heading or step text.

- [ ] **Step 5: Implement the minimal application shell**

Replace `frontend/src/App.jsx` with:

```jsx
import './styles.css'

export default function App() {
  return (
    <main className="page-frame">
      <header className="top-banner">
        <p className="brand">CIVICREEL AI</p>
        <p>Biến tài liệu tuyên truyền thành bản phân tích có căn cứ.</p>
      </header>

      <section className="app-panel">
        <p className="step-count">Bước 1 / 3</p>
        <h1>Tải tài liệu tuyên truyền</h1>
      </section>
    </main>
  )
}
```

Replace `frontend/src/styles.css` with:

```css
:root {
  font-family: "Times New Roman", Times, serif;
  color: #000;
  background: #d9d9d9;
}

* {
  box-sizing: border-box;
}

body {
  margin: 0;
  min-width: 320px;
}

button,
input,
textarea {
  font: inherit;
}

.page-frame {
  width: min(1180px, calc(100% - 32px));
  min-height: calc(100vh - 32px);
  margin: 16px auto;
  border: 8px solid #000;
  background: #fff;
}

.top-banner {
  padding: 16px;
  color: #fff;
  background: #000;
}

.brand,
h1 {
  margin: 0;
  font-family: "Arial Black", Helvetica, Arial, sans-serif;
}

.top-banner p:last-child {
  margin: 6px 0 0;
}

.app-panel {
  padding: 24px;
}

.step-count {
  display: inline-block;
  margin: 0 0 12px;
  padding: 6px 10px;
  border: 1px solid #000;
  background: #fcc20f;
  font-family: Helvetica, Arial, sans-serif;
  font-weight: 700;
}
```

- [ ] **Step 6: Run tests and production build**

Run:

```powershell
npm test
npm run build
```

Expected: all tests PASS and Vite creates `frontend/dist/` without build errors.

- [ ] **Step 7: Commit the bootstrap task after Git exists**

```powershell
git add frontend
git commit -m "chore: bootstrap CivicReel frontend"
```

---

### Task 2: Validate and Select a Local PDF

**Files:**
- Create: `frontend/src/utils/fileValidation.js`
- Create: `frontend/src/utils/fileValidation.test.js`
- Create: `frontend/src/steps/UploadStep.jsx`
- Create: `frontend/src/steps/UploadStep.test.jsx`
- Modify: `frontend/src/App.jsx`

**Interfaces:**
- Consumes: `App` application shell from Task 1.
- Produces:
  - `validatePdfFile(file: File | null): string`
  - `formatFileSize(bytes: number): string`
  - `UploadStep({ file, error, onFileSelect, onContinue })`

- [ ] **Step 1: Write failing unit tests for PDF validation**

Create `frontend/src/utils/fileValidation.test.js`:

```js
import { describe, expect, it } from 'vitest'
import { formatFileSize, validatePdfFile } from './fileValidation'

describe('validatePdfFile', () => {
  it('accepts a PDF with a compatible MIME type', () => {
    const file = new File(['pdf'], 'ke-hoach.pdf', {
      type: 'application/pdf',
    })

    expect(validatePdfFile(file)).toBe('')
  })

  it('accepts a PDF when the browser supplies no MIME type', () => {
    const file = new File(['pdf'], 'ke-hoach.PDF', { type: '' })

    expect(validatePdfFile(file)).toBe('')
  })

  it('rejects a file without a PDF extension', () => {
    const file = new File(['text'], 'ke-hoach.docx', {
      type: 'application/vnd.openxmlformats-officedocument.wordprocessingml.document',
    })

    expect(validatePdfFile(file)).toMatch(/chỉ hỗ trợ file pdf/i)
  })

  it('rejects an incompatible MIME type', () => {
    const file = new File(['image'], 'anh.pdf', { type: 'image/png' })

    expect(validatePdfFile(file)).toMatch(/không đúng định dạng pdf/i)
  })
})

describe('formatFileSize', () => {
  it('formats bytes as a readable size', () => {
    expect(formatFileSize(1536)).toBe('1.5 KB')
  })
})
```

- [ ] **Step 2: Run the utility tests and verify that they fail**

Run:

```powershell
npm test -- src/utils/fileValidation.test.js
```

Expected: FAIL because `fileValidation.js` does not exist.

- [ ] **Step 3: Implement the validation utility**

Create `frontend/src/utils/fileValidation.js`:

```js
export function validatePdfFile(file) {
  if (!file) {
    return 'Vui lòng chọn một file PDF.'
  }

  if (!file.name.toLowerCase().endsWith('.pdf')) {
    return 'Hệ thống hiện chỉ hỗ trợ file PDF.'
  }

  if (file.type && file.type !== 'application/pdf') {
    return 'File đã chọn không đúng định dạng PDF.'
  }

  return ''
}

export function formatFileSize(bytes) {
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`
}
```

- [ ] **Step 4: Run the utility tests**

Run:

```powershell
npm test -- src/utils/fileValidation.test.js
```

Expected: all five tests PASS.

- [ ] **Step 5: Write failing interaction tests for the upload step**

Create `frontend/src/steps/UploadStep.test.jsx`:

```jsx
import { fireEvent, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { vi } from 'vitest'
import UploadStep from './UploadStep'

describe('UploadStep', () => {
  it('passes a selected PDF to the parent', async () => {
    const user = userEvent.setup()
    const onFileSelect = vi.fn()
    const file = new File(['pdf'], 'tuyen-truyen.pdf', {
      type: 'application/pdf',
    })

    render(
      <UploadStep
        file={null}
        error=""
        onFileSelect={onFileSelect}
        onContinue={() => {}}
      />,
    )

    await user.upload(screen.getByLabelText(/chọn file pdf/i), file)

    expect(onFileSelect).toHaveBeenCalledWith(file)
  })

  it('passes a dropped PDF to the parent', () => {
    const onFileSelect = vi.fn()
    const file = new File(['pdf'], 'tuyen-truyen.pdf', {
      type: 'application/pdf',
    })

    render(
      <UploadStep
        file={null}
        error=""
        onFileSelect={onFileSelect}
        onContinue={() => {}}
      />,
    )

    fireEvent.drop(screen.getByText(/hoặc kéo và thả/i).parentElement, {
      dataTransfer: { files: [file] },
    })

    expect(onFileSelect).toHaveBeenCalledWith(file)
  })

  it('shows selected file metadata and enables continue', () => {
    const file = new File(['1234'], 'tuyen-truyen.pdf', {
      type: 'application/pdf',
    })

    render(
      <UploadStep
        file={file}
        error=""
        onFileSelect={() => {}}
        onContinue={() => {}}
      />,
    )

    expect(screen.getByText('tuyen-truyen.pdf')).toBeInTheDocument()
    expect(
      screen.getByRole('button', { name: /bắt đầu phân tích/i }),
    ).toBeEnabled()
  })

  it('announces a validation error', () => {
    render(
      <UploadStep
        file={null}
        error="Hệ thống hiện chỉ hỗ trợ file PDF."
        onFileSelect={() => {}}
        onContinue={() => {}}
      />,
    )

    expect(screen.getByRole('alert')).toHaveTextContent(/chỉ hỗ trợ file pdf/i)
  })
})
```

- [ ] **Step 6: Run the upload tests and verify that they fail**

Run:

```powershell
npm test -- src/steps/UploadStep.test.jsx
```

Expected: FAIL because `UploadStep.jsx` does not exist.

- [ ] **Step 7: Implement `UploadStep`**

Create `frontend/src/steps/UploadStep.jsx`:

```jsx
import { formatFileSize } from '../utils/fileValidation'

export default function UploadStep({
  file,
  error,
  onFileSelect,
  onContinue,
}) {
  function handleDrop(event) {
    event.preventDefault()
    onFileSelect(event.dataTransfer.files[0] ?? null)
  }

  return (
    <section aria-labelledby="upload-title">
      <p className="step-count">Bước 1 / 3</p>
      <h1 id="upload-title">Tải tài liệu tuyên truyền</h1>
      <p>File chỉ được kiểm tra trong trình duyệt và chưa được tải lên.</p>

      <div
        className="upload-zone"
        onDragOver={(event) => event.preventDefault()}
        onDrop={handleDrop}
      >
        <label htmlFor="pdf-file">Chọn file PDF</label>
        <input
          id="pdf-file"
          type="file"
          accept=".pdf,application/pdf"
          onChange={(event) => onFileSelect(event.target.files[0] ?? null)}
        />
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

      <button type="button" disabled={!file || Boolean(error)} onClick={onContinue}>
        Bắt đầu phân tích
      </button>
    </section>
  )
}
```

- [ ] **Step 8: Connect file selection to `App`**

In `frontend/src/App.jsx`, add:

```jsx
import { useState } from 'react'
import UploadStep from './steps/UploadStep'
import { validatePdfFile } from './utils/fileValidation'

const [file, setFile] = useState(null)
const [fileError, setFileError] = useState('')

function handleFileSelect(nextFile) {
  const nextError = validatePdfFile(nextFile)
  setFileError(nextError)
  setFile(nextError ? null : nextFile)
}
```

Render `UploadStep` inside `.app-panel` with:

```jsx
<UploadStep
  file={file}
  error={fileError}
  onFileSelect={handleFileSelect}
  onContinue={() => {}}
/>
```

- [ ] **Step 9: Run all tests**

Run:

```powershell
npm test
```

Expected: all Task 1 and Task 2 tests PASS.

- [ ] **Step 10: Commit the upload task after Git exists**

```powershell
git add frontend/src
git commit -m "feat: add local PDF selection"
```

---

### Task 3: Add Wizard Progress and Simulated Processing

**Files:**
- Create: `frontend/src/components/StepIndicator.jsx`
- Create: `frontend/src/steps/ProcessingStep.jsx`
- Create: `frontend/src/steps/ProcessingStep.test.jsx`
- Modify: `frontend/src/App.jsx`
- Modify: `frontend/src/App.test.jsx`

**Interfaces:**
- Consumes: valid file and `UploadStep.onContinue` from Task 2.
- Produces:
  - `StepIndicator({ currentStep: 1 | 2 | 3 })`
  - `ProcessingStep({ onComplete, intervalMs? })`
  - `App` transition from upload to processing to review.

- [ ] **Step 1: Write failing processing tests**

Create `frontend/src/steps/ProcessingStep.test.jsx`:

```jsx
import { act, render, screen } from '@testing-library/react'
import { vi } from 'vitest'
import ProcessingStep from './ProcessingStep'

describe('ProcessingStep', () => {
  it('shows all processing labels and completes once', () => {
    vi.useFakeTimers()
    const onComplete = vi.fn()

    render(<ProcessingStep onComplete={onComplete} intervalMs={10} />)

    expect(screen.getByText(/kiểm tra tài liệu/i)).toBeInTheDocument()
    expect(screen.getByText(/trích xuất văn bản/i)).toBeInTheDocument()
    expect(screen.getByText(/làm sạch kỹ thuật/i)).toBeInTheDocument()
    expect(screen.getByText(/phân tích nội dung/i)).toBeInTheDocument()

    for (let stage = 0; stage < 4; stage += 1) {
      act(() => vi.advanceTimersByTime(10))
    }
    expect(onComplete).toHaveBeenCalledTimes(1)

    vi.useRealTimers()
  })
})
```

- [ ] **Step 2: Run the processing test and verify that it fails**

Run:

```powershell
npm test -- src/steps/ProcessingStep.test.jsx
```

Expected: FAIL because `ProcessingStep.jsx` does not exist.

- [ ] **Step 3: Implement processing and step indicator components**

Create `frontend/src/components/StepIndicator.jsx`:

```jsx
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
```

Create `frontend/src/steps/ProcessingStep.jsx`:

```jsx
import { useEffect, useState } from 'react'

const stages = [
  'Kiểm tra tài liệu',
  'Trích xuất văn bản',
  'Làm sạch kỹ thuật',
  'Phân tích nội dung',
]

export default function ProcessingStep({ onComplete, intervalMs = 650 }) {
  const [completedCount, setCompletedCount] = useState(0)

  useEffect(() => {
    if (completedCount === stages.length) {
      onComplete()
      return undefined
    }

    const timer = window.setTimeout(
      () => setCompletedCount((count) => count + 1),
      intervalMs,
    )

    return () => window.clearTimeout(timer)
  }, [completedCount, intervalMs, onComplete])

  return (
    <section aria-labelledby="processing-title">
      <p className="step-count">Bước 2 / 3</p>
      <h1 id="processing-title">Đang chuẩn bị kết quả mẫu</h1>
      <p role="note">Đây là mô phỏng giao diện; chưa có file nào được gửi đi.</p>

      <ol className="processing-list">
        {stages.map((stage, index) => (
          <li key={stage}>
            <span>{stage}</span>
            <strong>{index < completedCount ? 'Hoàn tất' : 'Chờ'}</strong>
          </li>
        ))}
      </ol>
    </section>
  )
}
```

- [ ] **Step 4: Run the processing test**

Run:

```powershell
npm test -- src/steps/ProcessingStep.test.jsx
```

Expected: PASS.

- [ ] **Step 5: Write the failing end-to-end wizard transition test**

Add to `frontend/src/App.test.jsx`:

```jsx
import { act } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { vi } from 'vitest'

it('moves from upload through processing to review', async () => {
  vi.useFakeTimers()
  const user = userEvent.setup({
    advanceTimers: vi.advanceTimersByTime,
  })
  const file = new File(['pdf'], 'tuyen-truyen.pdf', {
    type: 'application/pdf',
  })

  render(<App />)
  await user.upload(screen.getByLabelText(/chọn file pdf/i), file)
  await user.click(screen.getByRole('button', { name: /bắt đầu phân tích/i }))

  expect(
    screen.getByRole('heading', { name: /đang chuẩn bị kết quả mẫu/i }),
  ).toBeInTheDocument()

  for (let stage = 0; stage < 4; stage += 1) {
    act(() => vi.advanceTimersByTime(650))
  }

  expect(
    screen.getByRole('heading', { name: /xem và xác nhận kết quả/i }),
  ).toBeInTheDocument()
  vi.useRealTimers()
})
```

- [ ] **Step 6: Run the application test and verify that it fails**

Run:

```powershell
npm test -- src/App.test.jsx
```

Expected: FAIL because `App` does not yet change steps or render the review heading.

- [ ] **Step 7: Connect wizard state in `App`**

Add to `App`:

```jsx
import ProcessingStep from './steps/ProcessingStep'
import StepIndicator from './components/StepIndicator'

const [step, setStep] = useState(1)
```

Render `<StepIndicator currentStep={step} />` below the header. Replace the fixed upload render with:

```jsx
{step === 1 && (
  <UploadStep
    file={file}
    error={fileError}
    onFileSelect={handleFileSelect}
    onContinue={() => setStep(2)}
  />
)}
{step === 2 && <ProcessingStep onComplete={() => setStep(3)} />}
{step === 3 && (
  <section aria-labelledby="review-placeholder-title">
    <p className="step-count">Bước 3 / 3</p>
    <h1 id="review-placeholder-title">Xem và xác nhận kết quả</h1>
  </section>
)}
```

- [ ] **Step 8: Run all tests**

Run:

```powershell
npm test
```

Expected: all tests PASS without timer warnings.

- [ ] **Step 9: Commit the wizard task after Git exists**

```powershell
git add frontend/src
git commit -m "feat: add simulated analysis wizard"
```

---

### Task 4: Render and Edit Mock Analysis with Evidence

**Files:**
- Create: `frontend/src/data/mockAnalysis.js`
- Create: `frontend/src/components/EvidenceCard.jsx`
- Create: `frontend/src/components/AnalysisField.jsx`
- Create: `frontend/src/components/ActionButtons.jsx`
- Create: `frontend/src/steps/ReviewStep.jsx`
- Create: `frontend/src/steps/ReviewStep.test.jsx`
- Modify: `frontend/src/App.jsx`

**Interfaces:**
- Consumes: Task 3 review step and wizard state.
- Produces:
  - `createMockAnalysis(): Analysis`
  - `analysisFields: Array<{ key, label, required, tintClass }>`
  - `EvidenceCard({ evidence })`
  - `AnalysisField({ config, value, error, confirmed, onChange })`
  - `ActionButtons({ confirmed, onConfirm, onEditAgain, onReset })`
  - `ReviewStep({ analysis, errors, confirmed, onFieldChange, onConfirm, onEditAgain, onReset })`

`Analysis` uses this shape:

```js
{
  topic: string,
  objective: string,
  primaryAudience: string,
  secondaryAudience: string,
  coreMessage: string,
  callToAction: string,
  mandatoryInformation: string,
  unclearInformation: string,
  evidence: Array<{
    id: string,
    page: number,
    quote: string,
    supports: string[],
  }>,
}
```

- [ ] **Step 1: Write the failing review rendering and editing tests**

Create `frontend/src/steps/ReviewStep.test.jsx`:

```jsx
import { fireEvent, render, screen } from '@testing-library/react'
import { vi } from 'vitest'
import { createMockAnalysis } from '../data/mockAnalysis'
import ReviewStep from './ReviewStep'

function renderReview(overrides = {}) {
  const props = {
    analysis: createMockAnalysis(),
    errors: {},
    confirmed: false,
    onFieldChange: vi.fn(),
    onConfirm: vi.fn(),
    onEditAgain: vi.fn(),
    onReset: vi.fn(),
    ...overrides,
  }

  render(<ReviewStep {...props} />)
  return props
}

describe('ReviewStep', () => {
  it('renders every analysis category and page evidence', () => {
    renderReview()

    expect(screen.getByLabelText(/chủ đề tuyên truyền/i)).toBeInTheDocument()
    expect(screen.getByLabelText(/mục tiêu tuyên truyền/i)).toBeInTheDocument()
    expect(screen.getByLabelText(/đối tượng chính/i)).toBeInTheDocument()
    expect(screen.getByLabelText(/đối tượng phụ/i)).toBeInTheDocument()
    expect(screen.getByLabelText(/thông điệp cốt lõi/i)).toBeInTheDocument()
    expect(screen.getByLabelText(/lời kêu gọi hành động/i)).toBeInTheDocument()
    expect(screen.getByLabelText(/bắt buộc giữ nguyên/i)).toBeInTheDocument()
    expect(screen.getByLabelText(/chưa rõ hoặc còn thiếu/i)).toBeInTheDocument()
    expect(screen.getByText(/trang 2/i)).toBeInTheDocument()
  })

  it('reports an edited value to the parent', () => {
    const props = renderReview()
    const topic = screen.getByLabelText(/chủ đề tuyên truyền/i)

    fireEvent.change(topic, {
      target: { value: 'Phòng chống cháy nổ' },
    })

    expect(props.onFieldChange).toHaveBeenLastCalledWith(
      'topic',
      'Phòng chống cháy nổ',
    )
  })
})
```

- [ ] **Step 2: Run the review tests and verify that they fail**

Run:

```powershell
npm test -- src/steps/ReviewStep.test.jsx
```

Expected: FAIL because the mock data and review components do not exist.

- [ ] **Step 3: Create mock data and field configuration**

Create `frontend/src/data/mockAnalysis.js`:

```js
export const analysisFields = [
  { key: 'topic', label: 'Chủ đề tuyên truyền', required: true, tintClass: 'tint-sage' },
  { key: 'objective', label: 'Mục tiêu tuyên truyền', required: true, tintClass: 'tint-sky' },
  { key: 'primaryAudience', label: 'Đối tượng chính', required: true, tintClass: 'tint-peach' },
  { key: 'secondaryAudience', label: 'Đối tượng phụ', required: false, tintClass: 'tint-lime' },
  { key: 'coreMessage', label: 'Thông điệp cốt lõi', required: true, tintClass: 'tint-periwinkle' },
  { key: 'callToAction', label: 'Lời kêu gọi hành động', required: true, tintClass: 'tint-salmon' },
  { key: 'mandatoryInformation', label: 'Thông tin bắt buộc giữ nguyên', required: true, tintClass: 'tint-steel' },
  { key: 'unclearInformation', label: 'Thông tin chưa rõ hoặc còn thiếu', required: false, tintClass: 'tint-olive' },
]

export function createMockAnalysis() {
  return {
    topic: 'Nâng cao ý thức phòng cháy, chữa cháy tại khu dân cư',
    objective: 'Giúp người dân nhận biết nguy cơ và chủ động phòng ngừa cháy nổ.',
    primaryAudience: 'Hộ gia đình tại khu dân cư',
    secondaryAudience: 'Chủ cơ sở kinh doanh nhỏ và ban quản lý khu phố',
    coreMessage: 'Phòng cháy từ sớm bảo vệ tính mạng, tài sản và cộng đồng.',
    callToAction: 'Kiểm tra nguồn điện, lối thoát nạn và trang bị phương tiện chữa cháy phù hợp.',
    mandatoryInformation: 'Giữ nguyên số điện thoại khẩn cấp 114 và các hướng dẫn an toàn trong tài liệu.',
    unclearInformation: 'Tài liệu chưa nêu thời gian tổ chức buổi hướng dẫn trực tiếp.',
    evidence: [
      {
        id: 'evidence-1',
        page: 2,
        quote: 'Mỗi hộ gia đình cần thường xuyên kiểm tra hệ thống điện và bảo đảm lối thoát nạn luôn thông thoáng.',
        supports: ['objective', 'callToAction'],
      },
      {
        id: 'evidence-2',
        page: 4,
        quote: 'Khi phát hiện cháy, nhanh chóng báo cho mọi người và gọi số 114.',
        supports: ['coreMessage', 'mandatoryInformation'],
      },
    ],
  }
}
```

- [ ] **Step 4: Implement the focused review components**

Create `frontend/src/components/EvidenceCard.jsx`:

```jsx
export default function EvidenceCard({ evidence }) {
  return (
    <article className="evidence-card">
      <p className="evidence-page">Trang {evidence.page}</p>
      <blockquote>{evidence.quote}</blockquote>
      <p className="evidence-support">
        Hỗ trợ: {evidence.supports.join(', ')}
      </p>
    </article>
  )
}
```

Create `frontend/src/components/AnalysisField.jsx`:

```jsx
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
      <textarea
        id={config.key}
        value={value}
        readOnly={confirmed}
        aria-invalid={Boolean(error)}
        aria-describedby={error ? errorId : undefined}
        onChange={(event) => onChange(config.key, event.target.value)}
      />
      {error && <p id={errorId} className="error-message">{error}</p>}
    </div>
  )
}
```

Create `frontend/src/components/ActionButtons.jsx`:

```jsx
export default function ActionButtons({
  confirmed,
  onConfirm,
  onEditAgain,
  onReset,
}) {
  return (
    <div className="action-buttons">
      <button type="button" className="button-secondary" onClick={onReset}>
        Chọn tài liệu khác
      </button>
      {confirmed ? (
        <button type="button" onClick={onEditAgain}>Chỉnh sửa lại</button>
      ) : (
        <button type="button" onClick={onConfirm}>Xác nhận kết quả</button>
      )}
    </div>
  )
}
```

- [ ] **Step 5: Implement `ReviewStep`**

Create `frontend/src/steps/ReviewStep.jsx`:

```jsx
import ActionButtons from '../components/ActionButtons'
import AnalysisField from '../components/AnalysisField'
import EvidenceCard from '../components/EvidenceCard'
import { analysisFields } from '../data/mockAnalysis'

export default function ReviewStep({
  analysis,
  errors,
  confirmed,
  onFieldChange,
  onConfirm,
  onEditAgain,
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
            <AnalysisField
              key={config.key}
              config={config}
              value={analysis[config.key]}
              error={errors[config.key]}
              confirmed={confirmed}
              onChange={onFieldChange}
            />
          ))}
          <ActionButtons
            confirmed={confirmed}
            onConfirm={onConfirm}
            onEditAgain={onEditAgain}
            onReset={onReset}
          />
        </form>
      </div>
    </section>
  )
}
```

- [ ] **Step 6: Connect editable mock data to `App`**

In `frontend/src/App.jsx`, import and initialize:

```jsx
import { createMockAnalysis } from './data/mockAnalysis'
import ReviewStep from './steps/ReviewStep'

const [analysis, setAnalysis] = useState(createMockAnalysis)
const [errors, setErrors] = useState({})
const [confirmed, setConfirmed] = useState(false)

function handleFieldChange(key, value) {
  setAnalysis((current) => ({ ...current, [key]: value }))
  setErrors((current) => ({ ...current, [key]: undefined }))
}
```

Replace the Task 3 review placeholder with:

```jsx
{step === 3 && (
  <ReviewStep
    analysis={analysis}
    errors={errors}
    confirmed={confirmed}
    onFieldChange={handleFieldChange}
    onConfirm={() => {}}
    onEditAgain={() => {}}
    onReset={() => {}}
  />
)}
```

- [ ] **Step 7: Run all tests**

Run:

```powershell
npm test
```

Expected: all tests PASS and every analysis category is rendered from `analysisFields`.

- [ ] **Step 8: Commit the review UI task after Git exists**

```powershell
git add frontend/src
git commit -m "feat: add editable mock analysis review"
```

---

### Task 5: Add Validation, Confirmation, Edit-Again, and Reset

**Files:**
- Modify: `frontend/src/App.jsx`
- Modify: `frontend/src/App.test.jsx`
- Modify: `frontend/src/steps/ReviewStep.test.jsx`

**Interfaces:**
- Consumes: editable `ReviewStep` and `analysisFields` from Task 4.
- Produces:
  - `validateAnalysis(analysis): Record<string, string>` inside `App.jsx`.
  - Working `onConfirm`, `onEditAgain`, and `onReset` handlers.

- [ ] **Step 1: Write failing confirmation tests**

Add to `frontend/src/steps/ReviewStep.test.jsx`:

```jsx
it('renders confirmed fields as read-only and offers edit again', () => {
  renderReview({ confirmed: true })

  expect(screen.getByText('ĐÃ XÁC NHẬN')).toBeInTheDocument()
  expect(screen.getByLabelText(/chủ đề tuyên truyền/i)).toHaveAttribute(
    'readonly',
  )
  expect(
    screen.getByRole('button', { name: /chỉnh sửa lại/i }),
  ).toBeInTheDocument()
})
```

Add to `frontend/src/App.test.jsx`:

```jsx
async function reachReview(user) {
  const file = new File(['pdf'], 'tuyen-truyen.pdf', {
    type: 'application/pdf',
  })
  await user.upload(screen.getByLabelText(/chọn file pdf/i), file)
  await user.click(screen.getByRole('button', { name: /bắt đầu phân tích/i }))
  for (let stage = 0; stage < 4; stage += 1) {
    act(() => vi.advanceTimersByTime(650))
  }
}

it('validates required analysis fields before confirmation', async () => {
  vi.useFakeTimers()
  const user = userEvent.setup({ advanceTimers: vi.advanceTimersByTime })

  render(<App />)
  await reachReview(user)

  const topic = screen.getByLabelText(/chủ đề tuyên truyền/i)
  await user.clear(topic)
  await user.click(screen.getByRole('button', { name: /xác nhận kết quả/i }))
  act(() => vi.advanceTimersByTime(16))

  expect(screen.getByText(/vui lòng nhập chủ đề tuyên truyền/i)).toBeInTheDocument()
  expect(topic).toHaveFocus()
  vi.useRealTimers()
})

it('confirms, unlocks, and resets the result', async () => {
  vi.useFakeTimers()
  const user = userEvent.setup({ advanceTimers: vi.advanceTimersByTime })

  render(<App />)
  await reachReview(user)

  await user.click(screen.getByRole('button', { name: /xác nhận kết quả/i }))
  expect(screen.getByText('ĐÃ XÁC NHẬN')).toBeInTheDocument()

  await user.click(screen.getByRole('button', { name: /chỉnh sửa lại/i }))
  expect(screen.getByText('AI GỢI Ý')).toBeInTheDocument()

  await user.click(screen.getByRole('button', { name: /chọn tài liệu khác/i }))
  expect(
    screen.getByRole('heading', { name: /tải tài liệu tuyên truyền/i }),
  ).toBeInTheDocument()
  expect(screen.queryByText('tuyen-truyen.pdf')).not.toBeInTheDocument()
  vi.useRealTimers()
})
```

- [ ] **Step 2: Run the new tests and verify that they fail**

Run:

```powershell
npm test -- src/App.test.jsx src/steps/ReviewStep.test.jsx
```

Expected: FAIL because confirmation, focus management, edit-again, and reset handlers are not connected.

- [ ] **Step 3: Implement required-field validation**

Add to `frontend/src/App.jsx` outside the component:

```jsx
import { analysisFields, createMockAnalysis } from './data/mockAnalysis'

function validateAnalysis(analysis) {
  return analysisFields.reduce((nextErrors, field) => {
    if (field.required && !analysis[field.key].trim()) {
      nextErrors[field.key] = `Vui lòng nhập ${field.label.toLowerCase()}.`
    }
    return nextErrors
  }, {})
}
```

Add these handlers inside `App`:

```jsx
function handleConfirm() {
  const nextErrors = validateAnalysis(analysis)
  setErrors(nextErrors)

  const firstInvalidKey = analysisFields.find(
    (field) => nextErrors[field.key],
  )?.key

  if (firstInvalidKey) {
    window.requestAnimationFrame(() => {
      document.getElementById(firstInvalidKey)?.focus()
    })
    return
  }

  setConfirmed(true)
}

function handleEditAgain() {
  setConfirmed(false)
}

function handleReset() {
  setStep(1)
  setFile(null)
  setFileError('')
  setAnalysis(createMockAnalysis())
  setErrors({})
  setConfirmed(false)
}
```

Pass these handlers to `ReviewStep`:

```jsx
onConfirm={handleConfirm}
onEditAgain={handleEditAgain}
onReset={handleReset}
```

- [ ] **Step 4: Run the focused confirmation tests**

Run:

```powershell
npm test -- src/App.test.jsx src/steps/ReviewStep.test.jsx
```

Expected: all focused tests PASS.

- [ ] **Step 5: Run the complete test suite**

Run:

```powershell
npm test
```

Expected: all tests PASS.

- [ ] **Step 6: Commit the state-completion task after Git exists**

```powershell
git add frontend/src
git commit -m "feat: complete analysis confirmation flow"
```

---

### Task 6: Apply the CivicReel 1996-Inspired Responsive Design

**Files:**
- Modify: `frontend/src/styles.css`
- Modify: `frontend/src/App.jsx`

**Interfaces:**
- Consumes: semantic class names and components from Tasks 1–5.
- Produces: responsive, keyboard-visible, square-cornered CivicReel AI visual presentation with no behavioral API changes.

- [ ] **Step 1: Add the approved design tokens**

Replace the existing `:root` block at the top of `frontend/src/styles.css` with:

```css
:root {
  font-family: "Times New Roman", Times, serif;
  color: #000;
  background: #d9d9d9;
  --ink: #000;
  --canvas: #fff;
  --primary: #e91d2a;
  --yellow: #fcc20f;
  --sage: #b3bd95;
  --salmon: #d77a7a;
  --peach: #e6915d;
  --lime: #c0d4a7;
  --sky: #9ab6c8;
  --steel: #a5b8c0;
  --periwinkle: #8c9ae0;
  --olive: #8e8a25;
  --link: #0000ee;
}
```

- [ ] **Step 2: Implement the shared square component styling**

Add:

```css
button,
input,
textarea {
  border-radius: 0;
}

button {
  min-height: 44px;
  padding: 8px 16px;
  border: 2px solid var(--ink);
  color: var(--canvas);
  background: var(--ink);
  font-family: Helvetica, Arial, sans-serif;
  font-weight: 700;
  cursor: pointer;
}

button:disabled {
  cursor: not-allowed;
  opacity: 0.55;
}

.button-secondary {
  color: var(--ink);
  background: var(--canvas);
}

button:focus-visible,
input:focus-visible,
textarea:focus-visible {
  outline: 4px solid var(--link);
  outline-offset: 2px;
}

.sticker {
  display: inline-block;
  padding: 6px 10px;
  border: 2px solid var(--ink);
  background: var(--yellow);
  font-family: Helvetica, Arial, sans-serif;
  font-weight: 700;
}

.error-message {
  padding: 8px;
  border: 2px solid var(--ink);
  border-left: 10px solid var(--primary);
  color: var(--ink);
  background: #ffd9dc;
  font-weight: 700;
}
```

- [ ] **Step 3: Style step progress, upload, and processing**

Add:

```css
.step-indicator {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 4px;
  margin: 0;
  padding: 8px;
  list-style: none;
  background: var(--ink);
}

.step-indicator li {
  min-height: 44px;
  padding: 12px;
  border: 1px solid var(--ink);
  background: var(--sky);
  font-family: Helvetica, Arial, sans-serif;
  font-weight: 700;
  text-align: center;
}

.step-indicator li:nth-child(2) {
  background: var(--yellow);
}

.step-indicator li:nth-child(3) {
  background: var(--sage);
}

.step-indicator li:not(.is-current) {
  filter: grayscale(0.75);
  opacity: 0.7;
}

.upload-zone {
  margin: 20px 0;
  padding: 36px 20px;
  border: 3px dashed var(--ink);
  background: var(--sky);
  text-align: center;
}

.upload-zone label {
  display: block;
  font-family: "Arial Black", Helvetica, Arial, sans-serif;
  font-size: 1.25rem;
}

.upload-zone input {
  width: min(100%, 420px);
  min-height: 44px;
  margin-top: 14px;
}

.file-summary,
.processing-list li {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  margin: 10px 0;
  padding: 12px;
  border: 2px solid var(--ink);
}

.processing-list {
  padding: 0;
  list-style: none;
}

.processing-list li:nth-child(odd) {
  background: var(--sage);
}

.processing-list li:nth-child(even) {
  background: var(--peach);
}
```

- [ ] **Step 4: Style review, evidence, and analysis fields**

Add:

```css
.review-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
}

.review-layout {
  display: grid;
  grid-template-columns: minmax(260px, 38%) minmax(0, 1fr);
  gap: 20px;
  align-items: start;
}

.review-layout aside,
.review-layout form {
  min-width: 0;
}

h2 {
  font-family: Helvetica, Arial, sans-serif;
}

.evidence-card {
  margin-bottom: 12px;
  border: 2px solid var(--ink);
  background: var(--canvas);
}

.evidence-page {
  margin: 0;
  padding: 8px 12px;
  border-bottom: 2px solid var(--ink);
  background: var(--yellow);
  font-family: Helvetica, Arial, sans-serif;
  font-weight: 700;
}

.evidence-card blockquote {
  margin: 0;
  padding: 16px;
  font-size: 1rem;
  line-height: 1.5;
}

.evidence-support {
  margin: 0;
  padding: 8px 12px;
  border-top: 1px solid var(--ink);
  font-size: 0.85rem;
}

.analysis-field {
  margin-bottom: 14px;
  border: 2px solid var(--ink);
}

.analysis-field label {
  display: block;
  padding: 9px 12px;
  border-bottom: 2px solid var(--ink);
  font-family: Helvetica, Arial, sans-serif;
  font-weight: 700;
}

.analysis-field textarea {
  display: block;
  width: 100%;
  min-height: 110px;
  padding: 12px;
  border: 0;
  resize: vertical;
  color: var(--ink);
  background: var(--canvas);
  line-height: 1.45;
}

.analysis-field textarea[readonly] {
  background: #f2f2f2;
}

.tint-sage label { background: var(--sage); }
.tint-sky label { background: var(--sky); }
.tint-peach label { background: var(--peach); }
.tint-lime label { background: var(--lime); }
.tint-periwinkle label { background: var(--periwinkle); }
.tint-salmon label { background: var(--salmon); }
.tint-steel label { background: var(--steel); }
.tint-olive label { background: var(--olive); }

.action-buttons {
  display: flex;
  justify-content: space-between;
  gap: 12px;
  margin-top: 20px;
}
```

- [ ] **Step 5: Add responsive rules**

Add:

```css
@media (max-width: 720px) {
  .page-frame {
    width: calc(100% - 16px);
    min-height: calc(100vh - 16px);
    margin: 8px;
    border-width: 4px;
  }

  .top-banner,
  .app-panel {
    padding: 16px;
  }

  .step-indicator {
    grid-template-columns: 1fr;
  }

  .review-heading,
  .action-buttons {
    align-items: stretch;
    flex-direction: column;
  }

  .review-layout {
    grid-template-columns: 1fr;
  }

  .file-summary {
    align-items: flex-start;
    flex-direction: column;
  }
}

@media (prefers-reduced-motion: reduce) {
  *,
  *::before,
  *::after {
    scroll-behavior: auto !important;
    transition-duration: 0.01ms !important;
  }
}
```

- [ ] **Step 6: Run automated verification**

Run:

```powershell
npm test
npm run build
```

Expected: all tests PASS and the production build completes without warnings caused by application code.

- [ ] **Step 7: Perform visual verification**

Run:

```powershell
npm run dev
```

Verify in the browser at desktop width `1280 × 800`:

- The black frame surrounds the app.
- The review screen is two columns with evidence at approximately 38%.
- All eight field labels use the configured flat tints.
- Buttons, inputs, cards, and frame have square corners.
- No Dell phone number, sales copy, product name, logo, or store control appears.

Verify at mobile width `390 × 844`:

- The step indicator stacks without horizontal overflow.
- Evidence appears before the form.
- Buttons stack and remain at least 44 pixels tall.
- No horizontal scrollbar appears.
- Keyboard focus remains visibly outlined.

- [ ] **Step 8: Commit the visual task after Git exists**

```powershell
git add frontend/src
git commit -m "style: apply CivicReel retro interface"
```

---

### Task 7: Final Scope and Quality Verification

**Files:**
- Modify only if verification exposes a defect in files already listed above.

**Interfaces:**
- Consumes: completed frontend from Tasks 1–6.
- Produces: verified prototype that satisfies the approved design spec.

- [ ] **Step 1: Run the complete automated test suite**

Run from `frontend/`:

```powershell
npm test
```

Expected: every test passes; no test is skipped.

- [ ] **Step 2: Run the production build**

Run:

```powershell
npm run build
```

Expected: Vite completes successfully and creates `frontend/dist/`.

- [ ] **Step 3: Audit prohibited scope**

Run from the project root:

```powershell
rg -n -i "openrouter|pdfpig|ffmpeg|video worker|audio worker|ocr|authorization|authentication|fetch\\(|axios|react-router|tailwind" frontend/src frontend/package.json
```

Expected: no implementation of backend calls, PDF parsing, media generation, authentication, router, or CSS framework. A match is acceptable only when it is user-facing explanatory copy saying that no upload occurs; inspect every match.

- [ ] **Step 4: Audit design-specific copy**

Run:

```powershell
rg -n -i "dell|1-800|online store|buy a dell|optiplex|latitude|poweredge" frontend/src
```

Expected: no matches.

- [ ] **Step 5: Perform the complete user-flow check**

In a browser:

1. Choose a non-PDF and verify an inline accessible error.
2. Choose a PDF and verify its name and size.
3. Start analysis and verify the four honest simulation stages.
4. Wait for the review screen.
5. Edit every analysis field.
6. Clear a required field and verify confirmation focuses it.
7. Restore the value and confirm.
8. Verify the form is read-only and `ĐÃ XÁC NHẬN` is visible.
9. Choose “Chỉnh sửa lại” and verify values remain.
10. Choose “Chọn tài liệu khác” and verify the application returns to an empty upload state.

- [ ] **Step 6: Commit any verification-only fixes after Git exists**

If verification required changes:

```powershell
git add frontend
git commit -m "fix: complete frontend verification"
```

If verification required no changes, do not create an empty commit.
