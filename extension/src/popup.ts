// The popup that opens from the toolbar button. Two screens:
// 1. Sign in, when there is no saved session.
// 2. The job found on the current tab, in a form to check and fix before saving it,
//    with the due follow-up reminders above it.

import {
  ApiError,
  createApplication,
  findDuplicates,
  login,
  logout,
  markReminderDone,
  type DuplicateApplication,
  type Reminder,
} from './api';
import { WEB_URL } from './config';
import { extractJob, type ExtractedJob } from './extractJob';
import {
  emptyForm,
  fromJob,
  toJob,
  validateJobForm,
  type JobFormErrors,
  type JobFormValues,
} from './jobForm';
import { syncReminders } from './reminderSync';
import { formatDay } from './reminders';
import { clearSession, getSession, saveSession, type Session } from './session';

function element<T extends HTMLElement>(id: string): T {
  return document.getElementById(id) as T;
}

const loading = element('loading');
const userGreeting = element('user-greeting');
const userName = element('user-name');
const logoutButton = element<HTMLButtonElement>('logout-button');

const loginView = element<HTMLFormElement>('login-view');
const emailInput = element<HTMLInputElement>('email');
const passwordInput = element<HTMLInputElement>('password');
const loginButton = element<HTMLButtonElement>('login-button');
const loginError = element('login-error');

const jobView = element('job-view');
const jobMessage = element('job-message');
const manualButton = element<HTMLButtonElement>('manual-button');
const jobForm = element<HTMLFormElement>('job-form');
const saveButton = element<HTMLButtonElement>('save-button');
const duplicateWarning = element('duplicate-warning');
const proceedButton = element<HTMLButtonElement>('proceed-button');
const jobError = element('job-error');
const boardLink = element<HTMLAnchorElement>('board-link');

const remindersView = element('reminders');
const reminderList = element<HTMLUListElement>('reminder-list');
const remindersError = element('reminders-error');

// Each form field has an input "job-<name>" and an error line "job-<name>-error".
const FORM_FIELDS = Object.keys(emptyForm()) as (keyof JobFormValues)[];

let session: Session | null = null;

function show(target: HTMLElement, visible: boolean): void {
  target.hidden = !visible;
}

function showError(target: HTMLElement, message: string | null): void {
  target.textContent = message ?? '';
  show(target, message !== null);
}

// ---------- Sign in and log out ----------

function showLogin(): void {
  session = null;
  show(loading, false);
  show(jobView, false);
  show(remindersView, false);
  show(userGreeting, false);
  show(logoutButton, false);
  show(loginView, true);
  emailInput.focus();
}

loginView.addEventListener('submit', async (event) => {
  event.preventDefault();
  loginButton.disabled = true;
  showError(loginError, null);

  try {
    session = await login(emailInput.value.trim(), passwordInput.value);
    await saveSession(session);
    passwordInput.value = '';
    await showJob();
  } catch (error) {
    showError(loginError, error instanceof ApiError ? error.message : 'Something went wrong.');
  } finally {
    loginButton.disabled = false;
  }
});

logoutButton.addEventListener('click', async () => {
  const token = session?.token;
  await clearSession();
  showLogin();
  // Without a session the badge is cleared.
  await syncReminders();

  // The local session is already gone; this also stops the token from working on the API.
  if (token) {
    await logout(token).catch(() => undefined);
  }
});

// Names can be up to 50 characters, more than the header fits. CSS cuts the name with an
// ellipsis; only then the tooltip (data-full-name, drawn by popup.css) shows it whole.
function showUserName(displayName: string): void {
  userName.textContent = displayName;
  show(userGreeting, true);
  if (userName.scrollWidth > userName.clientWidth) {
    userGreeting.dataset.fullName = displayName;
  } else {
    delete userGreeting.dataset.fullName;
  }
}

// ---------- The job on the current tab ----------

async function showJob(): Promise<void> {
  if (!session) {
    showLogin();
    return;
  }

  show(loading, false);
  show(loginView, false);
  showUserName(session.user.displayName);
  show(logoutButton, true);
  show(jobView, true);
  show(jobForm, false);
  show(boardLink, false);
  showError(jobError, null);
  jobMessage.textContent = 'Reading this page...';
  show(jobMessage, true);

  show(manualButton, false);

  // Runs next to the page reading, without waiting for it.
  void showReminders();

  const job = await readJobFromActiveTab();
  if (!job) {
    // The message says why; the user can still type the job in.
    show(manualButton, true);
    return;
  }

  showForm(fromJob(job));
  show(jobMessage, false);

  const duplicate = await findDuplicate(job);
  if (duplicate) {
    showDuplicateWarning(duplicate);
  }
}

// ---------- Due follow-ups ----------

// Lists the due reminders (the same check also updates the badge). Nothing is shown when none
// is due or when they could not be read: the reminders are a side note to saving a job.
async function showReminders(): Promise<void> {
  const reminders = await syncReminders();
  const due = (reminders ?? []).filter((reminder) => reminder.isDue);

  reminderList.replaceChildren(...due.map(createReminderItem));
  showError(remindersError, null);
  show(remindersView, due.length > 0);
}

// Built with DOM calls (not innerHTML), so a company name can never become markup.
function createReminderItem(reminder: Reminder): HTMLLIElement {
  const item = document.createElement('li');

  const text = document.createElement('a');
  text.href = `${WEB_URL}/applications/${reminder.applicationId}`;
  text.target = '_blank';
  text.rel = 'noreferrer';
  text.textContent = `${reminder.company}: ${reminder.title}`;

  const date = document.createElement('span');
  date.className = 'muted';
  date.textContent = formatDay(reminder.followUpOn);

  const doneButton = document.createElement('button');
  doneButton.type = 'button';
  doneButton.className = 'link-button';
  doneButton.textContent = 'Mark as done';
  doneButton.setAttribute('aria-label', `Mark the follow-up with ${reminder.company} as done`);
  doneButton.addEventListener('click', () => handleReminderDone(reminder, doneButton));

  item.append(text, date, doneButton);
  return item;
}

async function handleReminderDone(reminder: Reminder, button: HTMLButtonElement): Promise<void> {
  if (!session) {
    return;
  }

  button.disabled = true;
  showError(remindersError, null);
  try {
    await markReminderDone(reminder.applicationId, session.token);
    await showReminders();
  } catch (error) {
    if (error instanceof ApiError && error.status === 401) {
      await clearSession();
      showLogin();
      showError(loginError, 'Your session ended. Sign in again.');
      return;
    }
    showError(remindersError, error instanceof ApiError ? error.message : 'Something went wrong.');
    button.disabled = false;
  }
}

// The application already on the board that looks like this job, or null. Same-link
// matches come first from the API. A failed check is ignored: it is only a hint.
async function findDuplicate(job: ExtractedJob): Promise<DuplicateApplication | null> {
  if (!session) {
    return null;
  }
  try {
    const [first] = await findDuplicates(job, session.token);
    return first ?? null;
  } catch {
    return null;
  }
}

// Shows only the warning, with the form hidden behind "Save anyway": the same job is often
// opened twice, but it can also be a different post (a re-listing, the same title elsewhere).
function showDuplicateWarning(duplicate: DuplicateApplication): void {
  const stage = duplicate.stage.charAt(0).toUpperCase() + duplicate.stage.slice(1);
  duplicateWarning.textContent = duplicate.sameLink
    ? `You already saved this job. It is on your board in ${stage}. If you think this is a different job, check the details and save it anyway.`
    : `This looks like a job you already saved: "${duplicate.title}" at ${duplicate.company}, in ${stage}. If it is a different job, check the details and save it anyway.`;

  show(jobForm, false);
  show(duplicateWarning, true);
  show(proceedButton, true);
  // TODO(#32): link to the details of the saved application once that page exists.
  boardLink.href = `${WEB_URL}/kanban`;
  show(boardLink, true);
}

proceedButton.addEventListener('click', () => {
  show(duplicateWarning, false);
  show(proceedButton, false);
  show(boardLink, false);
  show(jobForm, true);
  element('job-title').focus();
});

manualButton.addEventListener('click', () => {
  show(jobMessage, false);
  show(manualButton, false);
  showForm(emptyForm());
  element('job-title').focus();
});

// ---------- The form to check and edit the job ----------

function showForm(values: JobFormValues): void {
  for (const field of FORM_FIELDS) {
    element<HTMLInputElement | HTMLTextAreaElement>(`job-${field}`).value = values[field];
  }
  showFieldErrors({});
  show(duplicateWarning, false);
  show(proceedButton, false);
  saveButton.disabled = false;
  show(jobForm, true);
}

function readForm(): JobFormValues {
  const values = emptyForm();
  for (const field of FORM_FIELDS) {
    values[field] = element<HTMLInputElement | HTMLTextAreaElement>(`job-${field}`).value;
  }
  return values;
}

function showFieldErrors(errors: JobFormErrors): void {
  for (const field of FORM_FIELDS) {
    showError(element(`job-${field}-error`), errors[field] ?? null);
  }
}

// Runs a small function inside the page to read its ld+json scripts. The activeTab
// permission allows it only on the tab where the user clicked the extension.
async function readJobFromActiveTab(): Promise<ExtractedJob | null> {
  const [tab] = await chrome.tabs.query({ active: true, currentWindow: true });

  if (tab?.id === undefined || !tab.url?.startsWith('http')) {
    jobMessage.textContent = 'JobTrail can only read web pages. Open a job post and try again.';
    return null;
  }

  let jsonLdTexts: string[];
  try {
    const [result] = await chrome.scripting.executeScript({
      target: { tabId: tab.id },
      func: () =>
        Array.from(
          document.querySelectorAll('script[type="application/ld+json"]'),
          (script) => script.textContent ?? '',
        ),
    });
    jsonLdTexts = result?.result ?? [];
  } catch {
    // The browser blocks extensions on some pages (the web store, other extensions).
    jobMessage.textContent = "The browser doesn't let extensions read this page.";
    return null;
  }

  const found = extractJob(jsonLdTexts, tab.url, htmlToText);
  if (!found) {
    jobMessage.textContent = 'This page has no job data that JobTrail can read.';
  }
  return found;
}

jobForm.addEventListener('submit', async (event) => {
  event.preventDefault();
  if (!session) {
    return;
  }

  showError(jobError, null);
  const errors = validateJobForm(readForm());
  showFieldErrors(errors);
  if (Object.keys(errors).length > 0) {
    return;
  }

  const job: ExtractedJob = toJob(readForm());
  saveButton.disabled = true;

  try {
    await createApplication(job, session.token);
    show(jobForm, false);
    jobMessage.textContent = `Saved "${job.title}" to your board.`;
    show(jobMessage, true);
    boardLink.href = `${WEB_URL}/kanban`;
    show(boardLink, true);
  } catch (error) {
    if (error instanceof ApiError && error.status === 401) {
      // The token expired or was logged out somewhere else: sign in again.
      await clearSession();
      showLogin();
      showError(loginError, 'Your session ended. Sign in again.');
      return;
    }

    if (error instanceof ApiError && Object.keys(error.fieldErrors).length > 0) {
      // The API names its fields like the form does (title, company, url, ...).
      const apiErrors: JobFormErrors = {};
      for (const field of FORM_FIELDS) {
        apiErrors[field] = error.fieldErrors[field]?.[0];
      }
      showFieldErrors(apiErrors);
    } else {
      showError(jobError, error instanceof ApiError ? error.message : 'Something went wrong.');
    }
    saveButton.disabled = false;
  }
});

// Job descriptions come as HTML. This keeps the text and the line breaks of paragraphs and
// list items. Some sites escape the HTML twice (&lt;p&gt;), so it runs a second time then.
function htmlToText(html: string): string {
  const once = toText(html);
  return /<[a-z][\s\S]*>/i.test(once) ? toText(once) : once;
}

function toText(html: string): string {
  const doc = new DOMParser().parseFromString(html, 'text/html');
  doc.querySelectorAll('br').forEach((br) => br.replaceWith('\n'));
  doc
    .querySelectorAll('p, div, li, h1, h2, h3, h4, h5, h6, tr')
    .forEach((block) => block.append('\n'));
  doc.querySelectorAll('li').forEach((item) => item.prepend('- '));

  return (doc.body.textContent ?? '')
    .replace(/[ \t]+/g, ' ')
    .replace(/ *\n */g, '\n')
    .replace(/\n{3,}/g, '\n\n')
    .trim();
}

// ---------- Start ----------

session = await getSession();
await showJob();
