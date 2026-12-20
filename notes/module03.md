# GitHub Actions Fundamentals and Your First Workflow: Student Notes (Module 03)

These notes cover the theory from Module 03. Use them to revise after the session and as a companion to the two labs. This module is the foundation for every module that follows, so it is worth reading the building-block definitions in section 2 until the words feel natural.

GitHub Actions evolves steadily. Runner images, action versions and menu labels change over time. Where something is likely to change, the notes say so, and the *Where to read more* section lists the official pages that stay current.

**What this module covers**

1. What GitHub Actions is and where it fits in the GitHub platform
2. Workflow building blocks: workflows, events, jobs, steps, actions and runners
3. Workflow file structure and the `.github/workflows` folder
4. Reading runs, logs and the Actions tab
5. Well-Architected Framework considerations: operational excellence and reliability through repeatable, automated runs
6. Lab companion for the two labs

**Contents**

- [1. What GitHub Actions is](#1-what-github-actions-is)
- [2. Workflow building blocks](#2-workflow-building-blocks)
- [3. Workflow file structure](#3-workflow-file-structure)
- [4. Reading runs, logs and the Actions tab](#4-reading-runs-logs-and-the-actions-tab)
- [5. Well-Architected considerations](#5-well-architected-considerations)
- [6. Lab companion](#6-lab-companion)
- [7. Reference: glossary, cheat sheet, self-check](#7-reference-glossary-cheat-sheet-self-check)

---

## 1. What GitHub Actions is

**GitHub Actions** is the automation and continuous integration / continuous delivery (CI/CD) service built into GitHub. You describe a process in a file stored in your repository. When something happens in the repository, such as a push, a pull request or an issue being opened, GitHub starts a machine, runs your process on it, and shows you the result.

Typical uses:

| Use | Example |
| --- | --- |
| **Continuous integration** | On every push or pull request, build the code and run the tests |
| **Continuous delivery** | After tests pass on the main branch, package the application and deploy it |
| **Quality and security checks** | Run linters, code scanning and dependency checks before a merge |
| **Repository automation** | Label new issues, greet first-time contributors, close stale pull requests |
| **Scheduled jobs** | Run a nightly report or clean-up |
| **Manual operations** | A button that runs a release or a database migration, with approval |

### Why teams use it

- **It lives next to the code.** The automation is a file in the repository, so it is versioned, reviewed in pull requests and travels with branches and forks.
- **It reacts to the whole platform.** Events are not limited to code changes. Issues, releases, comments, schedules and manual triggers can all start work.
- **It is reusable.** A large library of ready-made **actions** exists on the GitHub Marketplace, and your organization can share its own.
- **It is hosted for you.** GitHub provides the machines (runners), or you can bring your own.

### Where it fits in the platform

Actions is the engine that connects the other GitHub features you met in Module 01.

```mermaid
flowchart LR
    C[Code, branches and<br/>pull requests] -->|events| A[GitHub Actions]
    I[Issues and<br/>Projects] -->|events| A
    A -->|checks and status| C
    A -->|publish| P[GitHub Packages<br/>and releases]
    A -->|scan| S[Code scanning and<br/>dependency review]
    A -->|deploy| D[Cloud environments]
    CP[Copilot cloud agent] -.->|runs in an<br/>Actions-powered environment| A
```

- **Pull requests** show Actions results as *checks*. Branch protection and rulesets can require them to pass before a merge.
- **GitHub Packages** and releases are common destinations for build output.
- **Code scanning** (CodeQL) and **dependency review** run as workflows.
- **Environments** let a workflow pause for approval before it deploys.

### Cost and limits, in brief

Actions usage is measured in runner minutes. Standard GitHub-hosted runners are free for public repositories. For private repositories, each plan includes an allowance, and usage beyond it is billed. Allowances, prices and limits change, so check the current billing documentation instead of relying on figures in a course.

---

## 2. Workflow building blocks

Six terms describe every piece of GitHub Actions. Learn them together.

```mermaid
flowchart TD
    E[Event<br/>for example: push] -->|triggers| W[Workflow<br/>a YAML file]
    W --> J1[Job: build]
    W --> J2[Job: test]
    J1 -->|runs on| R1[Runner<br/>a fresh virtual machine]
    J2 -->|runs on| R2[Runner<br/>a fresh virtual machine]
    J1 --> S1[Step: uses an action]
    J1 --> S2[Step: run a command]
```

| Term | What it is | Analogy |
| --- | --- | --- |
| **Workflow** | A configurable automated process defined in one YAML file. A repository can have many workflows. | A recipe |
| **Event** | Something that happens and triggers a workflow: a push, a pull request, a schedule, a manual button, and many more. | The doorbell |
| **Job** | A set of steps that run together on one runner. A workflow has one or more jobs. | A stage of the recipe, done by one cook |
| **Step** | One task inside a job. It either runs a shell command or uses an action. | One instruction |
| **Action** | A reusable, packaged unit of work that a step can call, such as checking out code or installing a language runtime. | A ready-made ingredient or tool |
| **Runner** | The machine that executes a job. Hosted by GitHub, or self-hosted by you. | The kitchen |

### How they relate

- An **event** starts a **workflow run**. One workflow file produces many runs over time.
- A workflow contains **jobs**. A job contains **steps**.
- Every job runs on its **own runner**: a clean machine that exists only for that job and is thrown away afterwards (for GitHub-hosted runners).
- A **step** is either:
  - `run:` a command in a shell, or
  - `uses:` an **action**, with optional `with:` inputs.

### Jobs: parallel by default

Jobs in the same workflow run **in parallel** unless you say otherwise. To make one job wait for another, use `needs`.

```mermaid
flowchart LR
    B[build] --> T[test]
    B --> L[lint]
    T --> D[deploy]
    L --> D
```

*`build` runs first. `test` and `lint` run in parallel after it. `deploy` runs only when both succeed.*

Because each job gets a **separate runner**, a file created in one job does not exist in the next. To pass files between jobs, upload and download an **artifact**. To pass small values, use job **outputs**. You will practise both in later modules.

### Steps share one machine

Steps within a job run **one after another on the same runner**. They share the same file system. A file written in step 1 is there in step 2. Environment variables set inside a step do not carry over automatically to the next step unless you export them through the workflow's special files (covered later).

### Actions

An action is a small program packaged for reuse. You refer to it as `owner/repository@version`.

```yaml
- uses: actions/checkout@v7
```

- `actions/checkout` is an action maintained by GitHub that downloads your repository's code onto the runner.
- `@v7` is the **version** (a tag). You can also use a branch name or a full commit SHA.
- Actions come from three places: the **Marketplace** and public repositories, **your own repository** (`./.github/actions/...`), and your **organization's** shared repositories.

> **Remember:** Without `actions/checkout`, the runner starts **empty**. A workflow that needs your code must check it out first.

**Version pinning.** `@v7` follows a moving tag: if the author moves the tag, your workflow changes behaviour without any commit from you. Pinning to a full commit SHA is the most secure and repeatable choice. You will return to this in the security module.

Kinds of action, for awareness: **JavaScript** actions, **Docker container** actions and **composite** actions (a bundle of steps). You will build a composite action later in the course.

### Runners

A **runner** is a machine with the GitHub runner application installed. It waits for a job, runs it, reports the result and is cleaned up.

| Type | Who manages it | Notes |
| --- | --- | --- |
| **GitHub-hosted** | GitHub | Fresh virtual machine per job. Linux, Windows and macOS. Preinstalled tools. The easiest choice. |
| **Larger runners** | GitHub | More CPU and memory, and options such as static IP addresses, for organizations that need them. |
| **Self-hosted** | You | Your own machines, virtual machines or containers. Needed when a job must reach a private network or use special hardware. You are responsible for patching and security. |

You choose a runner with a **label** in `runs-on`.

```yaml
runs-on: ubuntu-latest
```

Common labels are `ubuntu-latest`, `windows-latest`, `macos-latest`, and versioned labels such as `ubuntu-24.04`.

> **Note on `-latest`:** it is a *moving label*. GitHub announces changes in advance, but the operating system behind `ubuntu-latest` changes over time. In late 2026, GitHub rolled the label forward from Ubuntu 24.04 to Ubuntu 26.04. Your workflow may start behaving differently without any change to your code. For a stable, repeatable pipeline you can pin an explicit label such as `ubuntu-24.04`, and upgrade deliberately. You can always see which image a job used in the **Set up job** log step.

---

## 3. Workflow file structure

### Where workflow files live

Workflow files are YAML files in the **`.github/workflows`** folder at the **root** of the repository.

```text
my-repository/
├── .github/
│   └── workflows/
│       ├── ci.yml
│       └── release.yml
├── src/
└── README.md
```

Rules that cause most "my workflow doesn't appear" problems:

- The folder must be named exactly `.github/workflows` (with the leading dot, lower case).
- Files must end in `.yml` or `.yaml`.
- GitHub reads only files **directly** inside that folder. Sub-folders are ignored.
- The workflow must exist on the branch that the event happens on. For a `push` trigger, it runs from the file as it exists on the pushed branch. Some other triggers (for example `schedule`, and `workflow_dispatch` buttons in the UI) use the file on the **default branch**.

### YAML in five minutes

Workflow files are written in **YAML**, a format that uses indentation to show structure.

| Rule | Example |
| --- | --- |
| Use **spaces**, never tabs. Two spaces per level is the convention. | `jobs:` then two spaces then `build:` |
| `key: value` pairs | `name: CI` |
| A **list** item starts with `-` | `- uses: actions/checkout@v7` |
| A **block** of text with `\|` keeps line breaks | see below |
| `#` starts a comment | `# build job` |
| Quote strings that contain `: ` or start with special characters | `"Result: ok"` |

```yaml
run: |
  echo "first line"
  echo "second line"
```

Indentation mistakes are the number one cause of "Invalid workflow file" errors. Use an editor with YAML support, and indent with spaces.

### An annotated example

This workflow is not part of the lab. It shows how the pieces fit together.

```yaml
# 1. Display name shown in the Actions tab
name: Hello Actions

# 2. The event(s) that start the workflow
on:
  push:
    branches: [ main ]
  workflow_dispatch:        # also allow a manual run

# 3. Jobs: each runs on its own runner
jobs:
  greet:                    # job id (used by "needs")
    name: Say hello         # display name (optional)
    runs-on: ubuntu-latest  # which runner
    steps:                  # steps run in order
      - name: Print a message       # a step that runs a shell command
        run: echo "Hello from GitHub Actions"

      - name: Check out the code    # a step that uses an action
        uses: actions/checkout@v7

      - name: List the files        # a step that runs another command
        run: ls -la
```

### The main keys

**Top level of a workflow**

| Key | Purpose |
| --- | --- |
| `name` | Display name in the Actions tab. If omitted, the file path is shown. |
| `run-name` | Name shown for each individual run. It can use expressions, for example the person who triggered it. |
| `on` | The event or events that start the workflow, with optional filters. |
| `permissions` | Access the automatic `GITHUB_TOKEN` gets. Set it to the minimum needed. |
| `env` | Environment variables for the whole workflow. |
| `defaults` | Default settings, such as the shell, for all jobs. |
| `concurrency` | Limit or cancel overlapping runs. |
| `jobs` | The jobs. **Required.** |

**Inside a job**

| Key | Purpose |
| --- | --- |
| `runs-on` | Runner label. **Required** for a standard job. |
| `steps` | The list of steps. **Required.** |
| `name` | Display name for the job |
| `needs` | Jobs that must succeed first |
| `if` | Run the job only when a condition is true |
| `env` | Environment variables for the job |
| `timeout-minutes` | Stop the job if it runs too long |
| `strategy` | Matrix builds: one job definition run across several versions or systems |
| `outputs` | Values the job passes on to later jobs |
| `permissions`, `environment`, `container`, `services` | Covered in later modules |

**Inside a step**

| Key | Purpose |
| --- | --- |
| `name` | Label shown in the log |
| `run` | A shell command or script |
| `uses` | An action to run |
| `with` | Inputs for an action |
| `env` | Environment variables for this step |
| `id` | Identifier, so later steps can read this step's outputs |
| `if` | Run the step only when a condition is true |
| `working-directory`, `shell` | Where and how a `run` step executes |

A step must have **either** `run` **or** `uses`, not both.

### Events: what starts a workflow

You choose events under `on:`. The ones you will meet most often:

| Event | Fires when | Notes |
| --- | --- | --- |
| `push` | Commits are pushed to a branch or a tag is pushed | With no filter, **any branch** counts |
| `pull_request` | A pull request is opened, updated or reopened (default activity types) | Runs on the merge result of the pull request |
| `workflow_dispatch` | Someone starts it manually from the Actions tab, the API or the CLI | Can define input fields |
| `schedule` | At times you define in cron syntax | Uses UTC and the default branch |
| `issues`, `issue_comment`, `release`, `workflow_call` and many more | The matching activity occurs | `workflow_call` makes a workflow reusable |

You can narrow an event with filters, for example only certain branches or paths.

```yaml
on:
  push:
    branches: [ main, 'release/**' ]
    paths: [ 'src/**' ]
```

Writing `on: push` with nothing else means **every push to every branch**. That is exactly what the second lab uses.

### Contexts, expressions and variables

Workflows can read information about the run with **expressions**, written `${{ ... }}`. The information is grouped into **contexts**.

| Context | What it holds | Example |
| --- | --- | --- |
| `github` | Facts about the run and the event | `${{ github.repository }}`, `${{ github.actor }}`, `${{ github.sha }}`, `${{ github.ref_name }}`, `${{ github.event_name }}` |
| `runner` | Facts about the machine | `${{ runner.os }}` |
| `env` | Variables set in the workflow | `${{ env.MY_VAR }}` |
| `secrets`, `vars` | Stored secrets and configuration variables | Later module |
| `needs`, `steps`, `matrix`, `inputs` | Results from other jobs and steps, matrix values and inputs | Later modules |

GitHub also sets **default environment variables** on the runner, such as `GITHUB_REPOSITORY`, `GITHUB_SHA`, `GITHUB_REF` and `GITHUB_ACTOR`, and `CI=true`. Most have a matching `github.*` context property.

**Two ways to read the same value**

```yaml
- run: echo "Repo is ${{ github.repository }}"   # GitHub substitutes the text BEFORE the shell runs
- run: echo "Repo is $GITHUB_REPOSITORY"          # the shell reads an environment variable
```

> **Security habit, starting now.** `${{ ... }}` is replaced by text *before* the shell sees the command. If a value is controlled by someone else, for example a branch name, a pull request title or an issue title, it can inject shell commands. For anything that a user can type, pass the value through `env:` and read it as a shell variable. Module 08 covers this in depth.
>
> ```yaml
> - name: Print the branch
>   env:
>     BRANCH: ${{ github.ref_name }}
>   run: echo "Branch is $BRANCH"
> ```

### Workflow commands and job summaries

Anything a step prints to the log is shown. Special lines starting with `::` are **workflow commands** that GitHub interprets, for example:

```text
::notice::Build finished
::warning::Cache was not found
::error::Tests failed
::group::Details
...lines folded under a heading...
::endgroup::
```

Notices, warnings and errors appear as **annotations** on the run summary page. A step can also write Markdown to the file named by `$GITHUB_STEP_SUMMARY`, and GitHub shows it as a **job summary** on the run page. This is a good way to publish a readable result.

---

## 4. Reading runs, logs and the Actions tab

### The Actions tab

Open your repository and select **Actions**.

| Area | What you see |
| --- | --- |
| **Left sidebar** | **All workflows**, then each workflow by name. Select one to filter the list. Management options for workflows are also here. |
| **Run list** | One row per **workflow run**: status icon, title (often the commit message, or the `run-name`), workflow name, branch, who triggered it and when, and how long it took |
| **Filters** | Filter by branch, actor, event or status, and search by name |
| **Run workflow** button | Appears for workflows that have `workflow_dispatch` |
| **Banners** | Messages such as "This workflow does not exist on the default branch" or an invalid-workflow error |

### Run status

| Status | Meaning |
| --- | --- |
| Queued / waiting | Waiting for a runner, or for an approval or another run |
| In progress | Running now |
| **Success** | All required jobs and steps succeeded |
| **Failure** | A job failed (a step exited with an error) |
| **Cancelled** | Stopped by a person, by a concurrency rule or by a timeout |
| **Skipped** | The job or step was not run because a condition (`if`) was false or a needed job did not succeed |

### The run summary page

Select a run to open it.

1. **Header**: the trigger (the event, commit and branch), status and total duration.
2. **Jobs list and graph**: each job, with its status. For workflows with `needs`, a graph shows the order.
3. **Annotations**: errors, warnings and notices raised by steps.
4. **Artifacts**: files uploaded by the run, available to download.
5. **Job summaries**: Markdown output from `$GITHUB_STEP_SUMMARY`.
6. **Actions on the run**: **Re-run all jobs**, **Re-run failed jobs**, and **Cancel workflow** for a run in progress.
7. **Workflow file** link: the exact file at the commit that ran. Always the right place to check what *really* ran.

### The job page and the log

Select a job to see its **steps**. Each step can be expanded to show its log.

| Step you did not write | What it is |
| --- | --- |
| **Set up job** | Shows the runner name, the **runner image and version**, the permissions given to `GITHUB_TOKEN`, and which actions were downloaded |
| **Run actions/checkout@...** (and other actions) | Log from each action step |
| **Post ...** steps | Clean-up that an action runs at the end, such as checkout's post step |
| **Complete job** | Final clean-up |

**Reading a log**

- Each line has a **timestamp**. Use them to find slow steps.
- A step has a green tick, a red cross or a grey skip icon. Start at the first red cross. Later failures are often only consequences.
- The command the step ran is shown at the top of its log, followed by its output. A shell step ends with the exit code. Any non-zero exit code fails the step.
- Use the **search log** box, **expand/collapse** controls and the **gear menu** (timestamps, full-screen view, download log archive, view raw logs).
- A group created with `::group::` appears as a collapsible section.

### Troubleshooting a first workflow

| Symptom | Likely cause |
| --- | --- |
| The workflow is not listed in the Actions tab | Wrong folder or file extension; file is not on the default branch for a trigger that needs it |
| Red "Invalid workflow file" message with a line number | YAML syntax or key-name mistake. Check indentation, tabs and missing colons. |
| The workflow is listed but did not run | The event does not match: branch or path filters, or you pushed to a branch where the file does not exist |
| A step fails with `command not found` | The tool is not installed on the runner. Install it with an action or a command. |
| `No such file or directory` for your code | You did not run `actions/checkout` |
| A job waits in the queue | No runner is free, or the runner label does not match any runner (common with self-hosted runners) |
| It worked yesterday and fails today without any commit | A moving label or a moving action tag changed (`ubuntu-latest`, `@v7`), or an external service changed |

### Re-running and debugging

- **Re-run failed jobs** retries only what failed. **Re-run all jobs** starts again from the beginning. A re-run uses the same commit and the same workflow file as the original run.
- When you re-run you can tick **Enable debug logging** to get extra diagnostic lines in the log.
- To investigate, print what you need to see (`echo`, `env`, `ls`), or print a whole context as JSON: `echo '${{ toJSON(github) }}'` in a **test** workflow. Do not do this in real workflows, because contexts may contain data you do not want in logs.
- Logs are kept for a limited period (the retention period is configurable and defaults to a number of days). Download what you need before it expires.

---

## 5. Well-Architected considerations

The outline asks you to think about **operational excellence** and **reliability** in automated runs. These are quality attributes borrowed from the well-architected frameworks that cloud providers publish.

> **A note on names.** *Operational excellence* and *reliability* are pillars of the Azure and AWS Well-Architected Frameworks. GitHub publishes its own **GitHub Well-Architected** framework, which has five pillars: **Productivity**, **Collaboration**, **Application Security**, **Governance** and **Architecture**. Reliability, resilience and observability sit mainly within *Architecture*, and operating practices within *Productivity* and *Governance*. The ideas are the same, so this module uses the two familiar terms and shows how GitHub Actions supports them.

### What automation gives you

A manual release process depends on a person remembering the steps, on their machine, on the day. An automated workflow runs the **same steps, the same way, every time**. That one idea is the root of both pillars.

### Operational excellence: run, watch and improve

| Principle | How it shows up in Actions |
| --- | --- |
| **Everything as code** | The pipeline is a file in the repository, with history, blame and review. Nobody clicks through a checklist. |
| **Review changes to the pipeline** | Treat `.github/workflows/` like application code: pull requests, required reviewers, and CODEOWNERS for the folder. |
| **Small, frequent changes** | Run on every push so problems are found minutes after they are introduced. |
| **Make runs observable** | Clear step names, `::group::` sections, annotations and job summaries so that anyone can see what happened. |
| **Name things well** | Descriptive workflow, job and step names make the Actions tab and the logs readable at a glance. |
| **Document intent** | Comments in the YAML for anything non-obvious, and a short README section on what each workflow does. |
| **Learn from failures** | Read failed runs, fix the cause rather than just re-running, and add a check so it cannot recur. |
| **Know who is told** | Failed runs notify the author. Teams can add alerts for failures on important branches. |

### Reliability: same result, recoverable when it fails

| Principle | How it shows up in Actions |
| --- | --- |
| **Repeatable runs** | Start from a clean runner every time. Do not rely on leftovers from previous runs. |
| **Pin what you depend on** | Pin runner labels (`ubuntu-24.04`), action versions (full commit SHA for third-party actions) and tool versions (for example the .NET SDK version). Moving labels are a common cause of "it broke on its own". |
| **Fail fast and loudly** | A failing command fails the step, and the job stops. Do not hide errors. |
| **Limit blast radius** | Set `timeout-minutes` so a hung job does not consume hours. Use `concurrency` to avoid two deployments at once. |
| **Idempotent steps** | A step that can run twice with the same outcome is safe to retry. |
| **Easy recovery** | **Re-run failed jobs**, manual `workflow_dispatch` triggers and artifacts let you recover without redoing everything. |
| **Isolation** | Each job gets a fresh runner, so one job cannot damage another. |
| **Least privilege** | Give `GITHUB_TOKEN` only the permissions each workflow needs. A workflow that cannot write cannot be abused to write. |
| **Plan for dependency failure** | Use caching, retries for flaky network steps, and consider mirrored or vendored dependencies for critical builds. |

### Why this matters in regulated industries

In banking, financial services and insurance, you must show *how* software reached production. An Actions run is evidence: who triggered it, which commit, which steps, what the result was and when. Reviewed workflow files, required checks and approval gates turn that evidence into **controls**. This is why the later modules on environments, secrets and security build on the habits from this module.

---

## 6. Lab companion

Your trainer will say which repository you use. Both labs use the **sample repository** for the course.

### Lab 1: Explore the Actions tab and read the log of a starter workflow run

**Goal:** become fluent at finding information in Actions, before you write your own workflow.

**Part A: Find your way around**

1. Open the sample repository on GitHub and select **Actions**.
2. In the left sidebar, list the workflows. Open the `.github/workflows` folder on the **Code** tab and match each workflow's name to its file.
3. Use the filters to show only runs on one branch, or only runs with one status.
4. Select the most recent run of the starter workflow and answer these questions:

   | Question | Your answer |
   | --- | --- |
   | Which event triggered the run? | |
   | Which commit and branch? | |
   | Who triggered it? | |
   | How long did the whole run take? | |
   | How many jobs are there, and in what order do they run? | |
   | Were any artifacts or annotations produced? | |

**Part B: Read the log**

5. Open one job and expand each step.
6. In **Set up job**, find:
   - the runner image name and version (which operating system did `ubuntu-latest` give you?),
   - the permissions given to `GITHUB_TOKEN`,
   - the list of actions that were downloaded.
7. Find the step that checks out the code. What commit did it check out? Does it match the one in the run header?
8. Find the slowest step using the timestamps.
9. Match each step in the log to a step in the workflow file. Open the file from the link on the run page.
10. Try these controls: search the log for a word, download the log archive, and copy a link to a single line.

**Part C: Check yourself**

11. If a step had failed, which line would you look at first? Why?
12. What does **Re-run failed jobs** do, and what does it not do?

### Lab 2: Create a first workflow that runs on every push and prints repository details

**Goal:** write, commit and watch your first workflow.

**What the workflow must do**

- Run on **every push**.
- Run one job on a GitHub-hosted Ubuntu runner.
- Print repository details to the log: the repository name, the branch, the commit SHA, the person who pushed, the event name and the runner's operating system.
- Optionally, check out the code and list its files.

**Steps**

1. In the repository, create the file `.github/workflows/repo-details.yml`. You can do this in your editor, or on github.com with **Add file → Create new file** (type the full path including the folders).
2. Write the workflow using the skeleton below. Fill in the blanks.
3. Commit the file to a branch. Because the trigger is `push`, the commit itself starts a run.
4. Open **Actions** and find your run.
5. Open the job and read your output in the log.
6. Change one message, commit again, and watch a second run start.

**Skeleton**

```yaml
name: ______________            # a clear display name

on: ______                      # which event starts it?

jobs:
  ______________:               # a job id
    runs-on: ______________     # which runner label?
    steps:
      - name: Print repository details
        env:
          BRANCH: ${{ github.ref_name }}
        run: |
          echo "Repository : ${{ github.repository }}"
          echo "Branch     : $BRANCH"
          echo "Commit     : ______________"
          echo "Pushed by  : ______________"
          echo "Event      : ______________"
          echo "Runner OS  : ______________"
```

**Hints**

- The `github` context has `repository`, `ref_name`, `sha`, `actor` and `event_name`. The `runner` context has `os`.
- A `run: |` block can hold several lines.
- Indent with spaces, two per level.
- To add the optional steps, add two more entries under `steps`. One uses `actions/checkout`, the other runs `ls -la`.

<details>
<summary>Check your work (a possible solution)</summary>

```yaml
name: Repository details

on: push

jobs:
  show-details:
    runs-on: ubuntu-latest
    steps:
      - name: Print repository details
        env:
          BRANCH: ${{ github.ref_name }}
        run: |
          echo "Repository : ${{ github.repository }}"
          echo "Branch     : $BRANCH"
          echo "Commit     : ${{ github.sha }}"
          echo "Pushed by  : ${{ github.actor }}"
          echo "Event      : ${{ github.event_name }}"
          echo "Runner OS  : ${{ runner.os }}"

      - name: Check out the code
        uses: actions/checkout@v7

      - name: List the files
        run: ls -la
```

</details>

**Why the branch name goes through `env`.** A branch name is typed by a person and can contain characters that the shell treats specially. Putting it in `env` and reading `$BRANCH` is the safe pattern. The repository name, commit SHA, actor and event name are controlled by GitHub or are restricted, so the direct form is acceptable for those. Make `env` your default habit.

**If it does not work**

| Symptom | What to check |
| --- | --- |
| No workflow appears under Actions | Is the path exactly `.github/workflows/repo-details.yml`? Is the file on a branch you pushed? |
| "Invalid workflow file" | Open the message. It gives the line. Check indentation and colons. |
| It did not run when you pushed | Are you on a branch that has the file? Does your `on:` say `push`? |
| A value prints as empty | Check the spelling of the context property |

**Stretch**

- Add `workflow_dispatch:` under `on:` and run the workflow manually from the Actions tab. Compare `github.event_name` between a push run and a manual run.
- Change `runs-on` to `windows-latest`. What breaks, and why? (Hint: the default shell.)
- Add `timeout-minutes: 5` to the job.
- Use `::notice::Hello` in a step and find the annotation on the run page.
- Write a short job summary: `echo "## Run details" >> "$GITHUB_STEP_SUMMARY"`.

---

## 7. Reference: glossary, cheat sheet, self-check

### Glossary

| Term | Meaning |
| --- | --- |
| **GitHub Actions** | GitHub's built-in automation and CI/CD service |
| **Workflow** | An automated process defined in a YAML file in `.github/workflows` |
| **Workflow run** | One execution of a workflow |
| **Event** | An activity that triggers a workflow |
| **Job** | A group of steps that run on one runner |
| **Step** | A single task: a shell command (`run`) or an action (`uses`) |
| **Action** | A reusable unit of work, referenced as `owner/repo@version` |
| **Runner** | The machine that executes a job |
| **GitHub-hosted runner** | A runner that GitHub provides and manages |
| **Self-hosted runner** | A runner that you provide and manage |
| **Label** | The name used in `runs-on` to select a runner |
| **Context** | A group of information available in expressions, such as `github` or `runner` |
| **Expression** | Text in `${{ ... }}` that GitHub evaluates |
| **Default environment variable** | A variable that GitHub sets on every runner, such as `GITHUB_SHA` |
| **Artifact** | A file or set of files saved from a run |
| **Annotation** | An error, warning or notice shown on the run page |
| **Job summary** | Markdown written to `$GITHUB_STEP_SUMMARY` and shown on the run page |
| **Marketplace** | The catalogue of shared actions |
| **YAML** | The indentation-based format used for workflow files |

### Cheat sheet

```yaml
name: CI                         # display name
on:                              # events
  push:
    branches: [ main ]
  pull_request:
  workflow_dispatch:
permissions:
  contents: read                 # least privilege for GITHUB_TOKEN
jobs:
  build:
    runs-on: ubuntu-24.04        # runner label
    timeout-minutes: 15
    steps:
      - uses: actions/checkout@v7          # action step
      - name: Show the commit
        run: echo "$GITHUB_SHA"            # command step
```

| Need | Use |
| --- | --- |
| Start on every push | `on: push` |
| Only some branches | `on: push: branches: [ main ]` |
| Add a manual button | `workflow_dispatch:` |
| Choose the machine | `runs-on: ubuntu-latest` |
| Get the code | `uses: actions/checkout@v7` |
| Run a command | `run: ...` |
| Run several lines | `run: \|` and indented lines |
| Read run information | `${{ github.repository }}`, `${{ github.sha }}`, `${{ github.actor }}` |
| Make one job wait for another | `needs: other-job` |
| Stop runaway jobs | `timeout-minutes` |

### Self-check

Answer without looking, then check below.

1. What is the difference between a workflow and a job?
2. What is a runner, and what happens to a GitHub-hosted runner after the job finishes?
3. Do jobs in the same workflow run in parallel or in sequence by default? How do you change that?
4. Where must workflow files be stored, and what extensions are allowed?
5. A step has `uses` and `run`. Is this allowed?
6. What does `on: push` with no filters mean?
7. What happens if you forget `actions/checkout`?
8. A run fails. Where do you look first, and why?
9. Why is `ubuntu-latest` a risk for repeatability, and what is the alternative?
10. Name two practices from this module that support *operational excellence* and two that support *reliability*.

**Answers**

1. A workflow is the whole automated process, defined in one YAML file. A job is one group of steps inside it that runs on one runner. A workflow has one or more jobs.
2. A runner is the machine that executes a job. A GitHub-hosted runner is a fresh virtual machine that is discarded after the job.
3. In parallel. Use `needs` to make a job wait for one or more other jobs.
4. In `.github/workflows` at the repository root, with the extension `.yml` or `.yaml`. Sub-folders are not read.
5. No. A step has either `run` or `uses`.
6. The workflow runs on every push to every branch (and tag pushes as well), whatever the content of the push.
7. The runner starts with no copy of your repository, so steps that need your files fail or find nothing.
8. Find the first failed step (red cross) in the job log and read the command and error just above the failure. Later errors are often side effects.
9. It is a moving label that GitHub updates to newer operating-system versions, so behaviour can change without a code change. Pin an explicit label such as `ubuntu-24.04` and upgrade deliberately.
10. Operational excellence, for example: pipeline as reviewed code, clear names and summaries, small frequent runs. Reliability, for example: pinning versions, `timeout-minutes`, fresh runners for every job, re-run failed jobs.

### Key takeaways

- Actions is automation that lives in your repository and reacts to events across the platform.
- Six terms to know: **workflow, event, job, step, action, runner**.
- Workflows are YAML files in `.github/workflows`. Indentation matters, and you indent with spaces.
- Jobs run in parallel on separate fresh runners, and steps run in order on one runner.
- Start reading a failed run at the first red step. **Set up job** tells you exactly what machine and image ran.
- Repeatable, observable, reviewed and pinned pipelines give you operational excellence and reliability.
- Keep user-controlled values out of `${{ }}` inside `run:`. Pass them through `env`.

### Where to read more

- Understanding GitHub Actions: <https://docs.github.com/en/actions/get-started/understand-github-actions>
- Workflow syntax reference: <https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax>
- Events that trigger workflows: <https://docs.github.com/en/actions/reference/workflows-and-actions/events-that-trigger-workflows>
- Contexts reference: <https://docs.github.com/en/actions/reference/workflows-and-actions/contexts>
- Variables reference: <https://docs.github.com/en/actions/reference/workflows-and-actions/variables>
- GitHub-hosted runners: <https://docs.github.com/en/actions/reference/runners/github-hosted-runners>
- Runner images and labels: <https://github.com/actions/runner-images>
- GitHub Well-Architected: <https://wellarchitected.github.com/>
