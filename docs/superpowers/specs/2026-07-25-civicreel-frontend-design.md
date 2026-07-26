# CivicReel AI Frontend Design

**Date:** 2026-07-25  
**Status:** Approved in conversation; awaiting review of the written spec

## 1. Purpose

Build the first frontend prototype for CivicReel AI. The prototype demonstrates the user journey from selecting a PDF to reviewing, editing, and confirming an AI analysis.

This phase is frontend-only. It uses a real local PDF selection and mock analysis data, but it does not upload the document, read PDF contents, or call a backend API.

## 2. Scope

### Included

- A three-step single-page wizard:
  1. Select a PDF.
  2. View a simulated analysis process.
  3. Review, edit, and confirm mock analysis results.
- Client-side PDF format validation.
- Display of selected file name and size.
- Mock processing stages.
- Editable analysis fields.
- Evidence excerpts with page numbers.
- Confirmed/read-only state.
- Ability to unlock a confirmed result for editing.
- Ability to reset the flow and select another document.
- Responsive desktop and mobile layouts.
- Focused component and interaction tests.

### Excluded

- Landing page.
- Document history or document management.
- User authentication and authorization.
- Backend integration or network upload.
- PDF parsing or embedded PDF viewer.
- OCR.
- PdfPig and OpenRouter integration.
- Database persistence.
- Video scripts, storyboards, image/video generation, speech, music, sound effects, captions, transitions, rendering, FFmpeg, and media workers.

## 3. Technology Decisions

- React with Vite.
- JSX structured close to semantic HTML.
- Plain CSS for styling.
- React component state for the wizard and form.
- Vitest and React Testing Library for frontend tests.

The first version does not use a router, UI component library, CSS framework, global state library, or form library.

## 4. Application Architecture

The frontend is a single-page wizard. The root `App` component owns the shared state:

- Current wizard step.
- Selected file metadata.
- Current analysis form values.
- Validation errors.
- Confirmation status.

The main screen components are:

### `UploadStep`

- Provides a file picker and drag-and-drop target.
- Accepts one PDF.
- Validates the `.pdf` extension and, when supplied by the browser, a compatible MIME type.
- Displays the selected file name and size.
- Does not read the PDF contents or send the file over the network.

### `ProcessingStep`

- Simulates the agreed processing stages:
  - Validate document.
  - Extract text.
  - Clean text.
  - Analyze content.
- Clearly presents the result as demonstration data.
- Advances to the review step after a short deterministic sequence.
- Does not simulate an API request or API failure.

### `ReviewStep`

- Uses a two-column desktop layout.
- Displays evidence excerpts on the left.
- Displays editable analysis fields on the right.
- Validates required fields before confirmation.
- Switches to a read-only confirmed state.
- Allows the user to select “Edit again” without losing their changes.

On small screens, the evidence section is placed above the analysis form.

Shared components are introduced only for clear repeated responsibilities:

- `StepIndicator`
- `EvidenceCard`
- `AnalysisField`
- `ActionButtons`

No additional abstraction is required for the first version.

## 5. Analysis Data

The frontend contains an internal mock object with:

- Propaganda topic.
- Propaganda objective.
- Primary audience.
- Secondary audience.
- Core message.
- Call to action.
- Information that must remain unchanged.
- Unclear or missing information.
- Evidence entries.

Each evidence entry contains:

- Page number.
- Quoted excerpt.
- The analysis field or fields supported by the excerpt.

This mock structure is presentation data only. It is not an approved backend DTO, database model, or API contract.

## 6. Interaction Flow

The state flow is:

`No file → Valid PDF selected → Simulated processing → Editing result → Confirmed result`

Additional transitions:

- “Edit again” moves from confirmed result to editing while retaining all values.
- “Choose another document” clears the selected file, form edits, errors, and confirmation state, then returns to the first step.

The frontend does not define a file-size limit because the backend upload policy has not been decided.

## 7. Validation and Error Handling

### File validation

- Reject files without a `.pdf` extension.
- When the browser provides a MIME type, reject a clearly incompatible type.
- Show the error adjacent to the upload control.
- Clear a previous file error after a valid selection or flow reset.

### Analysis validation

The following fields are required:

- Topic.
- Objective.
- Primary audience.
- Core message.
- Call to action.
- Information that must remain unchanged.

The following fields may be empty:

- Secondary audience.
- Unclear or missing information.

When confirmation fails:

- Show a clear message on each invalid field.
- Move focus to the first invalid field.
- Do not rely on color alone to communicate the error.

## 8. Visual Direction

The visual system adapts `DESIGN-dell-1996.md` to CivicReel AI instead of copying Dell-specific content.

### Retained design language

- A square black frame around the main application surface.
- Flat color blocks and strong black dividers.
- Square cards, buttons, and inputs.
- `Arial Black` or Helvetica-style fonts for headings.
- `Times New Roman` for long-form copy and evidence excerpts.
- Yellow sticker-style status labels.
- Ribbon-card colors used to group analysis sections.
- No gradients, soft shadows, or decorative rounded corners.

### CivicReel AI adaptations

- The header says `CIVICREEL AI` and includes a short product description.
- Dell product names, sales language, phone number, store navigation, seals, and branding are not used.
- Red is reserved for errors and high-attention actions.
- Sticker labels use relevant terms such as `PDF`, `AI GỢI Ý`, and `ĐÃ XÁC NHẬN`.
- Colored surfaces must retain sufficient contrast and readability.
- The layout is responsive instead of reproducing a fixed 760-pixel page.

### Responsive behavior

- Desktop review layout: evidence uses approximately 35–40% of the width; the form uses 60–65%.
- Mobile review layout: evidence appears first, followed by the form.
- The outer black frame becomes thinner on small screens.
- Controls have a minimum touch target of approximately 44 pixels.
- Content remains usable without horizontal scrolling at supported viewport widths.

## 9. Confirmation State

After successful confirmation:

- All analysis controls become read-only or disabled as appropriate.
- A visible `ĐÃ XÁC NHẬN` label appears.
- The user can choose “Edit again” to unlock the form.
- Existing edits remain intact.

This state exists only in frontend memory. Reloading the page resets the prototype.

## 10. Testing Strategy

Use Vitest and React Testing Library to cover:

- Accepting a valid PDF.
- Rejecting a non-PDF file.
- Rendering selected file metadata.
- Moving through all three wizard steps.
- Displaying the mock analysis and evidence.
- Editing analysis values.
- Preventing confirmation when a required value is missing.
- Focusing the first invalid field.
- Locking fields after confirmation.
- Unlocking fields with “Edit again”.
- Resetting all state when selecting another document.
- Essential accessible names, validation messages, and form semantics.

Tests do not cover backend services, network upload, PdfPig, OpenRouter, or database behavior.

## 11. Success Criteria

The frontend design is successful when:

- A user can select a local PDF and understand that it has not been uploaded.
- The three-step workflow is understandable without instruction.
- The mock processing state leads to an editable analysis.
- Every agreed analysis category is visible and editable.
- Each evidence item shows a page number and excerpt.
- Required fields are validated before confirmation.
- Confirmation produces an obvious read-only state.
- The interface remains usable on desktop and mobile.
- The visual identity clearly references catalog-era web design while remaining readable and specific to CivicReel AI.

