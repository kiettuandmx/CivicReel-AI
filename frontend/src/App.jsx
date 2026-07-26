import { useState } from 'react'
import { analyzeDocument, confirmAnalysis } from './api/documentsApi'
import StepIndicator from './components/StepIndicator'
import { analysisFields } from './data/mockAnalysis'
import ProcessingStep from './steps/ProcessingStep'
import ReviewStep from './steps/ReviewStep'
import UploadStep from './steps/UploadStep'
import { validatePdfFile } from './utils/fileValidation'
import './styles.css'

function createEmptyAnalysis() {
  return {
    topic: '', objective: '', primaryAudience: '', secondaryAudience: '',
    coreMessage: '', callToAction: '', mandatoryInformation: '',
    unclearInformation: '', evidence: [],
  }
}

function toEditableAnalysis(value) {
  return {
    ...value,
    mandatoryInformation: value.mandatoryInformation.join('\n'),
    unclearInformation: value.unclearOrMissingInformation.join('\n'),
    evidence: value.evidence.map((item, index) => ({
      id: `evidence-${index + 1}`,
      page: item.pageNumber,
      quote: item.quote,
      supports: [item.field],
      reason: item.reason,
    })),
  }
}

function lines(value) {
  return value.split('\n').map((item) => item.trim()).filter(Boolean)
}

function toApiAnalysis(value) {
  return {
    topic: value.topic,
    objective: value.objective,
    primaryAudience: value.primaryAudience,
    secondaryAudience: value.secondaryAudience,
    coreMessage: value.coreMessage,
    callToAction: value.callToAction,
    mandatoryInformation: lines(value.mandatoryInformation),
    unclearOrMissingInformation: lines(value.unclearInformation),
    evidence: value.evidence.map((item) => ({
      field: item.supports[0],
      pageNumber: item.page,
      quote: item.quote,
      reason: item.reason,
    })),
  }
}

function validateAnalysis(analysis) {
  return analysisFields.reduce((nextErrors, field) => {
    if (field.required && !analysis[field.key].trim()) {
      nextErrors[field.key] = `Vui lòng nhập ${field.label.toLowerCase()}.`
    }
    return nextErrors
  }, {})
}

export default function App() {
  const [step, setStep] = useState(1)
  const [file, setFile] = useState(null)
  const [fileError, setFileError] = useState('')
  const [documentId, setDocumentId] = useState(null)
  const [analysis, setAnalysis] = useState(createEmptyAnalysis)
  const [errors, setErrors] = useState({})
  const [submitError, setSubmitError] = useState('')
  const [confirming, setConfirming] = useState(false)
  const [confirmed, setConfirmed] = useState(false)

  function handleFileSelect(nextFile) {
    const nextError = validatePdfFile(nextFile)
    setFileError(nextError)
    setFile(nextError ? null : nextFile)
  }

  async function handleAnalyze() {
    if (!file) return
    setFileError('')
    setStep(2)
    try {
      const response = await analyzeDocument(file)
      setDocumentId(response.documentId)
      setAnalysis(toEditableAnalysis(response.analysis))
      setStep(3)
    } catch (error) {
      setFileError(error.message)
      setStep(1)
    }
  }

  function handleFieldChange(key, value) {
    setAnalysis((current) => ({ ...current, [key]: value }))
    setErrors((current) => ({ ...current, [key]: undefined }))
    setSubmitError('')
  }

  async function handleConfirm() {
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

    setConfirming(true)
    setSubmitError('')
    try {
      const response = await confirmAnalysis(documentId, toApiAnalysis(analysis))
      setAnalysis(toEditableAnalysis(response.analysis))
      setConfirmed(true)
    } catch (error) {
      setSubmitError(error.message)
    } finally {
      setConfirming(false)
    }
  }

  function handleReset() {
    setStep(1)
    setFile(null)
    setFileError('')
    setDocumentId(null)
    setAnalysis(createEmptyAnalysis())
    setErrors({})
    setSubmitError('')
    setConfirming(false)
    setConfirmed(false)
  }

  return (
    <main className="page-frame">
      <header className="top-banner">
        <p className="brand">CIVICREEL AI</p>
        <p>Biến tài liệu tuyên truyền thành bản phân tích có căn cứ.</p>
      </header>
      <StepIndicator currentStep={step} />
      <section className="app-panel">
        {step === 1 && (
          <UploadStep file={file} error={fileError}
            onFileSelect={handleFileSelect} onContinue={handleAnalyze} />
        )}
        {step === 2 && <ProcessingStep />}
        {step === 3 && (
          <ReviewStep analysis={analysis} errors={errors}
            submitError={submitError} confirming={confirming}
            confirmed={confirmed} onFieldChange={handleFieldChange}
            onConfirm={handleConfirm} onReset={handleReset} />
        )}
      </section>
    </main>
  )
}
