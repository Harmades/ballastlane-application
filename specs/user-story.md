# User Story: Tasked

## Story

> **As a** busy professional juggling many commitments,
> **I want to** create an account, sign in, and manage my own list of tasks with a status and a due date,
> **so that** I always know what I need to do next and nothing slips past its deadline.

## Persona

**Maya, project coordinator.** She tracks follow-ups from meetings during the day and checks them on her phone between calls. She wants to capture a task in seconds, see what's overdue at a glance, and be sure nobody else can see her list.

## Acceptance criteria

Rules referenced as `BR-…` are defined in [business-rules.md](business-rules.md).

### Account

| # | Scenario |
|---|---|
| AC-01 | **Given** I am a new visitor, **when** I register with a valid email, display name, and password, **then** my account is created and I can sign in. |
| AC-02 | **Given** an account already exists for an email (case-insensitive), **when** I register with it again, **then** I see "This email is already registered" (BR-U-02). |
| AC-03 | **Given** I enter a weak password, **when** I submit the form, **then** I see which password rule failed (BR-U-03). |
| AC-04 | **Given** I have an account, **when** I sign in with the right credentials, **then** I land on my task list. |
| AC-05 | **Given** I enter a wrong email or password, **when** I sign in, **then** I see a generic "Invalid email or password" message that does not reveal which one was wrong (BR-U-07). |
| AC-06 | **Given** I am not signed in, **when** I open the task list URL, **then** I am redirected to the sign-in page. |
| AC-07 | **Given** my session expired, **when** I perform any action, **then** I am sent back to sign in. |

### Tasks

| # | Scenario |
|---|---|
| AC-10 | **Given** I am signed in, **when** I create a task with a title and due date, **then** it appears in my list with the status "Not started" (BR-T-05). |
| AC-11 | **Given** I leave the title empty or set a due date in the past, **when** I save, **then** I see a validation message next to the field and nothing is saved (BR-T-01, BR-T-07). |
| AC-12 | **Given** I have tasks, **when** I open my list, **then** I see only my own tasks, sorted by due date with the soonest first. |
| AC-13 | **Given** I have tasks in several statuses, **when** I filter by status, **then** only tasks with that status are shown. |
| AC-14 | **Given** a task's due date has passed and it is not completed, **when** I view my list, **then** the task is visibly marked as overdue (BR-T-11). |
| AC-15 | **Given** I own a task, **when** I edit its title, description, status, or due date, **then** the changes are saved and shown. |
| AC-16 | **Given** I opened a task to edit and it changed elsewhere (in another tab), **when** I save, **then** I am told it was modified and asked to reload (BR-T-10). |
| AC-17 | **Given** I own a task, **when** I delete it and confirm, **then** it disappears from my list. |
| AC-18 | **Given** a task belongs to another user, **when** I try to open, edit, or delete it by URL or through the API, **then** it behaves as if the task does not exist (BR-T-09). |
| AC-19 | **Given** I am on a phone (360 px wide), **when** I use the app, **then** every flow works without horizontal scrolling. |

## Out of scope

- Password reset, email verification, and changing profile details
- Sharing tasks, assigning tasks to others, comments, attachments, and reminders
- Refresh tokens and "remember me"
- Admin roles
