# Triggers, Jobs and Expressions: Student Notes (Module 04)

These notes cover the theory from Module 04. Use them to revise after the session and as a companion to the three labs. In Module 03 you learned the parts of a workflow. In this module you learn to control **when** a workflow runs, **how** its jobs relate to each other, **what** each run covers, and **how much** it costs.

GitHub Actions changes steadily. Limits, labels and runner images move over time. Where something is likely to change, the notes say so, and the *Where to read more* section lists the official pages that stay current.

**What this module covers**

1. Events: `push`, `pull_request`, `workflow_dispatch` and `schedule`, with branch and path filters
2. Jobs, steps, job dependencies and conditions
3. Matrix strategy for several language versions or platforms
4. Contexts, expressions and environment variables
5. Concurrency and timeouts
6. Well-Architected Framework considerations: performance efficiency and cost optimisation through targeted triggers and cancelled duplicate runs
7. Lab companion for the three labs

**Contents**

- [1. Events and filters](#1-events-and-filters)
- [2. Jobs, dependencies and conditions](#2-jobs-dependencies-and-conditions)
- [3. Matrix strategy](#3-matrix-strategy)
- [4. Contexts, expressions and environment variables](#4-contexts-expressions-and-environment-variables)
- [5. Concurrency and timeouts](#5-concurrency-and-timeouts)
- [6. Well-Architected considerations](#6-well-architected-considerations)
- [7. Lab companion](#7-lab-companion)
- [8. Reference: glossary, cheat sheet, self-check](#8-reference-glossary-cheat-sheet-self-check)

---

## 1. Events and filters

The `on:` key says which events start the workflow. You can name one event, a list of events, or a map of events with options.

```yaml
on: push                          # one event

on: [ push, pull_request ]        # several events, no options

on:                               # events with options
  push:
    branches: [ main ]
  pull_request:
  workflow_dispatch:
```

### The four events in this module

| Event | Starts when | Runs against |
| --- | --- | --- |
| `push` | Commits are pushed to a branch, or a tag is pushed | The pushed commit, on the pushed branch or tag |
| `pull_request` | A pull request is opened, updated with new commits, or reopened (the default activity types) | A temporary **merge** of the pull request into its base branch |
| `workflow_dispatch` | A person starts it manually from the Actions tab, the GitHub CLI or the API | The branch or tag you choose |
| `schedule` | A cron time that you define is reached | The latest commit on the **default branch** |

### `push`

Pushes to any branch start the workflow unless you filter.

```yaml
on:
  push:
    branches:
      - main
      - 'release/**'        # release/1.0, release/2.0/hotfix, and so on
    tags:
      - 'v*'                # tags such as v1.0.0
    paths:
      - 'src/**'
```

### `pull_request`

By default, three **activity types** start a run: `opened`, `synchronize` (new commits were pushed to the pull request) and `reopened`. You can list others, for example `ready_for_review`, `labeled` or `closed`.

```yaml
on:
  pull_request:
    types: [ opened, synchronize, reopened, ready_for_review ]
    branches: [ main ]          # the BASE branch the pull request targets
```

Points to remember:

- For `pull_request`, `branches` refers to the **target (base) branch**, not the branch that has the changes.
- The run uses the result of merging your branch into the base, so you test what would actually land.
- For a pull request from a **fork**, GitHub gives the run a read-only token and no secrets. For first-time contributors, a maintainer must approve the run. This protects your repository from untrusted code. Module 08 returns to this.

### `workflow_dispatch`: a manual button

Adding `workflow_dispatch:` puts a **Run workflow** button on the workflow's page in the Actions tab. You can ask the person for **inputs**.

```yaml
on:
  workflow_dispatch:
    inputs:
      environment:
        description: Where to run
        type: choice
        options: [ dev, test ]
        default: dev
      verbose:
        description: Print extra detail
        type: boolean
        default: false
      reason:
        description: Why are you running this?
        type: string
        required: false
```

- Input types are `string`, `boolean`, `choice`, `number` and `environment`.
- Read an input with `${{ inputs.NAME }}`. (The older form `github.event.inputs.NAME` also works but always gives text.)
- The number of inputs is limited. At the time of writing a workflow can define up to 25. Check the current documentation.
- The button appears only when the workflow file exists on the **default branch**. You can then pick another branch to run it on.
- You need write access to the repository to run it.

> **Treat inputs as untrusted text.** A person types them. When you use an input inside a `run:` command, pass it through `env:` (see section 4).

### `schedule`: run at set times

```yaml
on:
  schedule:
    - cron: '30 3 * * 1-5'       # 03:30 UTC, Monday to Friday
```

A cron expression has five fields:

```text
┌───────── minute         (0 - 59)
│ ┌─────── hour           (0 - 23)
│ │ ┌───── day of month   (1 - 31)
│ │ │ ┌─── month          (1 - 12)
│ │ │ │ ┌─ day of week    (0 - 6, Sunday = 0)
│ │ │ │ │
* * * * *
```

| Symbol | Meaning | Example |
| --- | --- | --- |
| `*` | Every value | `* * * * *` |
| `,` | A list | `0 6,18 * * *` runs at 06:00 and 18:00 |
| `-` | A range | `0 9 * * 1-5` runs at 09:00, Monday to Friday |
| `/` | A step | `*/15 * * * *` runs every 15 minutes |

Rules and gotchas:

- **Default time zone is UTC.** India Standard Time is UTC+05:30, so **09:00 IST is 03:30 UTC**, written `30 3 * * *`. GitHub added an optional `timezone:` field (an IANA name such as `Asia/Calcutta`) beside each `cron:` entry in 2026, which avoids the manual conversion. Use whichever your trainer asks for, and always check the documentation for the current syntax.
- **Minimum interval is five minutes.** Shorter intervals are not supported.
- **Default branch only.** Scheduled workflows run from the file on the default branch, and a schedule written only on a feature branch does nothing.
- **Runs can be delayed**, sometimes by many minutes, when GitHub is busy. A schedule is not a precise clock, so never rely on it for exact timing.
- **Inactivity.** In a public repository, scheduled workflows are automatically disabled after 60 days with no repository activity. You can re-enable them in the Actions tab.
- **Several schedules** in one workflow are allowed. The context `github.event.schedule` tells you which one fired.
- `@daily`, `@hourly` and similar shortcuts are not supported.

### Branch and path filters

Filters narrow *when* an event is allowed to start the workflow. They are the main tool for avoiding unnecessary runs.

| Filter | Meaning |
| --- | --- |
| `branches` | Run only for these branches. Supports patterns. |
| `branches-ignore` | Run for every branch except these |
| `tags`, `tags-ignore` | The same, for tags |
| `paths` | Run only if at least one changed file matches |
| `paths-ignore` | Run unless **all** changed files match |

**Pattern characters**

| Pattern | Matches |
| --- | --- |
| `*` | Any characters except `/`. `feature-*` matches `feature-login`. |
| `**` | Any characters including `/`. `release/**` matches `release/1.0/fix`. |
| `?` | One character |
| `!` at the start | Excludes what the pattern matches. It must come after a positive pattern. |

```yaml
on:
  pull_request:
    branches:
      - main
      - 'release/**'
    paths:
      - 'src/**'
      - '!src/docs/**'      # but not documentation inside src
```

**How filters combine**

```mermaid
flowchart TD
    E[Event happens] --> T{Event type<br/>matches on:?}
    T -- no --> X1[No run]
    T -- yes --> B{Branch or tag<br/>filter matches?}
    B -- no --> X2[No run]
    B -- yes --> P{Path filter<br/>matches changed files?}
    P -- no --> X3[No run]
    P -- yes --> R[Workflow run starts]
```

- When you use **both** `branches` and `paths`, **both** must match. They work as AND.
- You cannot use `branches` and `branches-ignore` for the same event. Use `branches` with `!` patterns instead. The same rule applies to `paths` and `paths-ignore`.
- Filters apply to the event. Edit the filter, and the next event uses the new filter.
- A tag push does not match a `branches` filter, and a branch push does not match a `tags` filter.

> **Required checks and path filters.** If a workflow is skipped because of a path filter, the status checks it would have reported never appear. When branch protection or a ruleset marks that check as *required*, the pull request can wait forever with "Expected — Waiting for status to be reported". Plan for this: either do not path-filter workflows that provide required checks, or add a small always-running job that reports the check.

---

## 2. Jobs, dependencies and conditions

### Jobs run in parallel by default

Every job under `jobs:` starts at the same time on its own runner, unless it **needs** another job.

```yaml
jobs:
  build:
    runs-on: ubuntu-latest
    steps:
      - run: echo "build"

  test:
    needs: build                # waits for build to succeed
    runs-on: ubuntu-latest
    steps:
      - run: echo "test"

  lint:
    needs: build
    runs-on: ubuntu-latest
    steps:
      - run: echo "lint"

  deploy:
    needs: [ test, lint ]       # waits for both
    runs-on: ubuntu-latest
    steps:
      - run: echo "deploy"
```

```mermaid
flowchart LR
    build --> test
    build --> lint
    test --> deploy
    lint --> deploy
```

- `needs` takes one job id or a list.
- If a needed job **fails or is skipped**, the dependent job is **skipped**, unless you override it with an `if` condition that uses a status function.
- Circular dependencies are an error.
- Jobs do not share files. To pass data, use job **outputs** (small values) or **artifacts** (files).

### Passing a value between jobs

```yaml
jobs:
  build:
    runs-on: ubuntu-latest
    outputs:
      version: ${{ steps.ver.outputs.version }}
    steps:
      - id: ver
        run: echo "version=1.2.${{ github.run_number }}" >> "$GITHUB_OUTPUT"

  report:
    needs: build
    runs-on: ubuntu-latest
    steps:
      - run: echo "Built version ${{ needs.build.outputs.version }}"
```

A step writes `name=value` to the file whose path is in `$GITHUB_OUTPUT`. The job lists it under `outputs`. A later job reads it through the `needs` context.

### Conditions with `if`

`if:` can be placed on a **job** or on a **step**. When it evaluates to false, the job or step is **skipped**.

```yaml
steps:
  - name: Only on the main branch
    if: github.ref == 'refs/heads/main'
    run: echo "on main"

  - name: Only for pull requests
    if: github.event_name == 'pull_request'
    run: echo "this is a pull request"

  - name: Only when a matrix value is 9
    if: matrix.dotnet-version == '9.0.x'
    run: echo "SDK 9"
```

You do not need `${{ }}` around an `if` expression. If the expression *starts* with `!`, wrap it in `${{ }}` or quotes, because YAML treats a leading `!` specially.

### Status check functions

By default, a step runs only if all previous steps succeeded. These functions change that.

| Function | True when |
| --- | --- |
| `success()` | All previous steps (or needed jobs) succeeded. This is the **default** when you write no status function. |
| `failure()` | Any previous step or needed job failed |
| `always()` | Always, even if the run was cancelled |
| `cancelled()` | The run was cancelled |

```yaml
steps:
  - name: Run the tests
    run: dotnet test

  - name: Upload the test report even if tests failed
    if: always()
    run: echo "uploading report"

  - name: Tell someone it failed
    if: failure()
    run: echo "::error::Tests failed. See the log."
```

A job can inspect another job's result with `needs.<job-id>.result`, which is `success`, `failure`, `cancelled` or `skipped`.

```yaml
  notify:
    needs: [ build, test ]
    if: ${{ always() && needs.test.result == 'failure' }}
    runs-on: ubuntu-latest
    steps:
      - run: echo "Tests failed, sending a notification"
```

> **Use `always()` with care.** A step with `always()` also runs after a cancellation, which can hold up a runner. `if: ${{ !cancelled() }}` is often better when you want "run unless someone cancelled".

### Letting a step fail without failing the job

`continue-on-error: true` on a step (or job) means a failure of that step does not fail the job. Use it for optional checks such as a report that is nice to have. Do not use it to hide real problems.

---

## 3. Matrix strategy

A **matrix** runs the same job several times with different values, such as language versions or operating systems. You write the job once. GitHub creates one job per combination.

```yaml
jobs:
  build:
    runs-on: ubuntu-latest
    strategy:
      matrix:
        dotnet-version: [ '8.0.x', '9.0.x' ]
    steps:
      - uses: actions/checkout@v7
      - uses: actions/setup-dotnet@v5
        with:
          dotnet-version: ${{ matrix.dotnet-version }}
      - run: dotnet --version
```

This creates **two** jobs. In each one, `${{ matrix.dotnet-version }}` holds that job's value. The job names in the Actions tab show the values, such as `build (8.0.x)` and `build (9.0.x)`.

```mermaid
flowchart LR
    W[One job definition<br/>build] --> J1[build 8.0.x]
    W --> J2[build 9.0.x]
```

### More than one dimension

Two dimensions multiply: 2 versions times 3 operating systems gives 6 jobs.

```yaml
strategy:
  matrix:
    os: [ ubuntu-latest, windows-latest, macos-latest ]
    dotnet-version: [ '8.0.x', '9.0.x' ]
runs-on: ${{ matrix.os }}
```

(`runs-on` belongs to the job, next to `strategy`.)

### Shaping the matrix

| Option | What it does |
| --- | --- |
| `exclude` | Removes specific combinations |
| `include` | Adds combinations, or adds extra values to existing combinations |
| `fail-fast` | Default `true`: when one matrix job fails, GitHub cancels the others that are still running. Set `false` to let all finish and see every result. |
| `max-parallel` | Limits how many matrix jobs run at the same time |

```yaml
strategy:
  fail-fast: false
  max-parallel: 2
  matrix:
    os: [ ubuntu-latest, windows-latest ]
    dotnet-version: [ '8.0.x', '9.0.x' ]
    exclude:
      - os: windows-latest
        dotnet-version: '8.0.x'
    include:
      - os: ubuntu-latest
        dotnet-version: '10.0.x'
        experimental: true
```

A matrix can generate at most 256 jobs per workflow run.

### Why use a matrix

- **Compatibility.** Prove the code builds on the versions and platforms you support.
- **Less duplication.** One definition instead of copies that drift apart.
- **Speed.** Combinations run in parallel.

### Costs of a matrix

Each combination is a separate job and consumes runner minutes. Use a matrix for what you truly support, and put combinations that you only want occasionally on a schedule instead of on every push.

> **A matrix tests what you install, not necessarily what you ship.** A matrix of SDK versions proves that your code *builds* with each SDK. To prove it *runs* on a particular runtime, your tests and target frameworks must exercise it.

---

## 4. Contexts, expressions and environment variables

### Contexts

A **context** is an object holding information. You read it inside an **expression**, written `${{ ... }}`.

| Context | Holds | Examples |
| --- | --- | --- |
| `github` | The run and the event | `github.repository`, `github.ref`, `github.ref_name`, `github.sha`, `github.actor`, `github.event_name`, `github.run_id`, `github.run_number`, `github.head_ref`, `github.base_ref`, `github.event.schedule` |
| `env` | Variables set in the workflow | `env.MY_VAR` |
| `vars` | Configuration variables stored in repository, organization or environment settings | `vars.APP_NAME` |
| `secrets` | Secrets stored in settings (Module 06) | `secrets.API_KEY` |
| `inputs` | Inputs of a manual or reusable workflow | `inputs.reason` |
| `matrix` | The values of the current matrix job | `matrix.dotnet-version` |
| `needs` | Outputs and results of jobs this job depends on | `needs.build.result` |
| `steps` | Outputs and results of earlier steps in this job | `steps.ver.outputs.version` |
| `job`, `runner`, `strategy` | Details of the current job, runner and matrix strategy | `runner.os` |

Not every context is available everywhere. For example, `matrix` cannot be used in a top-level `name`, and `secrets` cannot be used in an `if` on a job. The documentation has a *context availability* table.

> **Dumping a context for learning:** `echo '${{ toJSON(github) }}'` prints everything in the `github` context. Do this only in a **test** workflow, never in real pipelines.

### Expressions

Inside `${{ }}` you can use literals, operators and functions.

**Literals:** `true`, `false`, `null`, numbers, and strings in **single quotes** (`'text'`).

**Operators**

| Operator | Meaning |
| --- | --- |
| `( )` | Grouping |
| `.` or `[ ]` | Property access |
| `!` | Not |
| `<` `<=` `>` `>=` | Comparison |
| `==` `!=` | Equality. Comparing strings **ignores case**. |
| `&&` | And |
| `\|\|` | Or |

**Useful functions**

| Function | Purpose | Example |
| --- | --- | --- |
| `contains(search, item)` | True if the text or list contains the item | `contains(github.ref, 'release')` |
| `startsWith(text, prefix)` / `endsWith(text, suffix)` | Prefix and suffix tests | `startsWith(github.ref, 'refs/tags/')` |
| `format('{0}-{1}', a, b)` | Build a string | `format('v{0}', github.run_number)` |
| `join(list, ', ')` | Join a list into text | |
| `toJSON(x)` / `fromJSON(text)` | Convert to and from JSON | |
| `hashFiles('**/packages.lock.json')` | A hash of the matching files, often used as a cache key | |
| `success()`, `failure()`, `always()`, `cancelled()` | Status checks (section 2) | |

**Truthiness.** In a condition, `false`, `0`, `-0`, `""`, `''` and `null` count as false. Everything else is true. Note that the text `'false'` is true, because it is a non-empty string. This surprises people who use boolean workflow inputs in older syntax.

**Two layers of evaluation**

```yaml
- run: echo "Branch ${{ github.ref_name }}"   # GitHub replaces the expression BEFORE the shell runs
- run: echo "Branch $GITHUB_REF_NAME"         # the shell reads an environment variable
```

An expression is evaluated by GitHub. A `$VARIABLE` is evaluated by the shell on the runner. They are different mechanisms, and they work at different times.

### Environment variables

An **environment variable** is a named value that programs on the runner can read. In a workflow you set them with `env:` at three levels. The closest level wins.

```yaml
env:                              # workflow level: every job and step
  APP_NAME: demo
  LOG_LEVEL: info

jobs:
  build:
    runs-on: ubuntu-latest
    env:                          # job level: every step in this job
      LOG_LEVEL: debug
    steps:
      - name: Show values
        env:                      # step level: only this step
          LOG_LEVEL: trace
          GREETING: Hello
        run: |
          echo "$APP_NAME"        # demo
          echo "$LOG_LEVEL"       # trace
          echo "$GREETING"        # Hello
```

**Default variables.** GitHub also sets variables on every runner, such as `CI`, `GITHUB_REPOSITORY`, `GITHUB_SHA`, `GITHUB_REF`, `GITHUB_REF_NAME`, `GITHUB_ACTOR`, `GITHUB_EVENT_NAME`, `GITHUB_RUN_ID`, `GITHUB_RUN_NUMBER` and `RUNNER_OS`. They are available to commands in `run:` steps but not in `env` context expressions.

**Setting a variable for later steps.** A variable you create with `export` inside a step lasts only for that step. To pass one to **later steps in the same job**, write to the file `$GITHUB_ENV`.

```yaml
- name: Set a variable
  run: echo "BUILD_LABEL=build-${{ github.run_number }}" >> "$GITHUB_ENV"

- name: Use it in a later step
  run: echo "Label is $BUILD_LABEL"
```

| Need | Use |
| --- | --- |
| A value for steps in the same job | `$GITHUB_ENV` |
| A value for a later job | A step output, then job `outputs` and `needs` |
| A non-secret setting stored in GitHub | `vars` (configuration variable) |
| A secret | `secrets` (Module 06) |

### Keep user-controlled values out of `run:` expressions

GitHub substitutes `${{ ... }}` as plain text **before** the shell runs. If the value can be typed by someone else, such as a branch name, pull request title, issue title or a manual input, that text can contain shell commands. The safe pattern is to put the value in `env:` and read it as a shell variable.

```yaml
# Risky
- run: echo "Reason is ${{ inputs.reason }}"

# Safer
- env:
    REASON: ${{ inputs.reason }}
  run: echo "Reason is $REASON"
```

Module 08 covers script injection in depth. Make the safe pattern your habit now.

---

## 5. Concurrency and timeouts

### The problem

You push a commit. A minute later, you push another. Without any control, both runs continue, and the first one is already out of date. On a busy team, this wastes minutes and delays results. For a **deployment**, two runs at the same time can even conflict.

### Concurrency groups

A **concurrency group** is a name. GitHub allows only **one running** and **one pending** run for each group name.

```yaml
concurrency:
  group: ${{ github.workflow }}-${{ github.ref }}
  cancel-in-progress: true
```

- `group` is any string, usually built from expressions. Runs that produce the **same** string compete. This example gives each workflow and branch (or pull request) its own group.
- `cancel-in-progress: true` cancels the run that is already in progress when a newer one arrives.
- If `cancel-in-progress` is false or absent, the new run **waits** until the running one finishes. If another run is already waiting, the older waiting run is cancelled and replaced by the newest.
- Concurrency can be set at the **workflow** level (applies to the whole run) or at the **job** level.

```mermaid
sequenceDiagram
    participant A as Push 1
    participant B as Push 2
    participant G as Concurrency group
    A->>G: run 1 starts
    Note over G: run 1 in progress
    B->>G: run 2 arrives
    G-->>A: run 1 cancelled (cancel-in-progress: true)
    Note over G: run 2 in progress
```

**Choosing the setting**

| Workflow type | Recommended |
| --- | --- |
| Build and test on pushes and pull requests | `cancel-in-progress: true`. Only the newest commit matters. |
| Deployment to an environment | `cancel-in-progress: false`. Never stop a deployment halfway. Let runs queue one after another. |
| Scheduled job | Usually a group with `cancel-in-progress: false`, so that a slow run is not killed by the next trigger |

A cancelled run shows as **Cancelled** in the Actions tab. That is normal and intentional. It is not a failure.

### Timeouts

A job that hangs, for example waiting for a network call that never returns, keeps a runner busy and keeps billing. The default maximum for a job on a GitHub-hosted runner is **360 minutes (6 hours)**. That is far too long for most jobs.

```yaml
jobs:
  build:
    runs-on: ubuntu-latest
    timeout-minutes: 15          # whole job
    steps:
      - name: Run tests
        timeout-minutes: 10      # just this step
        run: dotnet test
```

- Set `timeout-minutes` on **every job**, to a value a little above the normal duration.
- Set a step timeout on steps that call external systems or can hang.
- A job or step that exceeds its timeout is cancelled and fails.
- Timeouts are a **reliability** and a **cost** control at the same time.

---

## 6. Well-Architected considerations

This module's pillars from the outline are **performance efficiency** and **cost optimisation**. Both are quality attributes from the cloud providers' well-architected frameworks. GitHub's own Well-Architected Framework has five pillars: Productivity, Collaboration, Application Security, Governance and Architecture. Performance and cost ideas sit mainly in *Productivity* and *Architecture*. The ideas are the same, so this module uses the familiar terms.

### The central idea

**Do the right work, only when it is needed, and stop work that no longer matters.** Every workflow run uses runner minutes and, more importantly, a developer's waiting time. A pipeline that is fast and focused keeps feedback quick and the bill small.

### Performance efficiency

| Practice | How it helps |
| --- | --- |
| **Targeted triggers** | Branch and path filters stop a documentation change from running a full build and test. |
| **Parallel jobs** | Independent jobs (build, lint, tests) run at the same time. Use `needs` only where order truly matters. |
| **Matrix with `max-parallel` and `fail-fast`** | Cover the platforms you need, and stop early on failure when the other results are no longer useful. |
| **Cancel duplicate runs** | `concurrency` with `cancel-in-progress` stops runs for commits that are already superseded, so the newest result arrives sooner. |
| **Fast feedback first** | Put quick checks (lint, unit tests) before slow ones (integration tests, deployment) and let later jobs depend on them. |
| **Conditional steps and jobs** | Skip work that does not apply, for example run deployment steps only on the main branch. |
| **Right-sized runners** | Choose a runner with enough CPU and memory for the job. Do not run a small task on an oversized runner. |
| **Caching** | Reuse downloaded dependencies between runs (later modules). |

### Cost optimisation

| Practice | How it saves |
| --- | --- |
| **Path and branch filters** | Fewer runs means fewer billed minutes. |
| **Cancel duplicates** | A run that is cancelled early stops consuming minutes. |
| **Timeouts** | A hung job can no longer burn hours. |
| **Schedule with care** | A nightly run costs about 30 runs a month. A run every five minutes costs about 8,600. Choose the slowest schedule that meets the need. |
| **Matrix discipline** | Every combination is another job. Keep the matrix to what you support. Run large matrices on a schedule. |
| **Runner choice** | Linux runners are the least expensive. Windows and macOS runners consume minutes at a higher rate, so use them only for jobs that require them. |
| **Do not repeat work** | Build once and share the result as an artifact, instead of rebuilding in each job. |
| **Watch usage** | Review billing and usage reports for the heaviest workflows and repositories. |

Billing rules, allowances and rates change. Check the current Actions billing documentation before you plan a budget.

### A reasonable CI pattern

```text
Pull request  → build and test (paths: code only, cancel duplicates, timeout)
Push to main  → build, test, publish artifact (one run at a time)
Nightly       → full matrix and slower checks (schedule)
Manual        → release or hot-fix (workflow_dispatch with approval)
```

Each trigger matches a purpose, and none of them runs more than it needs.

---

## 7. Lab companion

Your trainer will say which repository you use. The examples assume the course's .NET sample repository whose application code is in the `Demoappaz204/` folder and whose default branch is `master`. Adapt names to your repository.

Work on a **branch**, not on the default branch, wherever the lab says so. Remember that workflow files in the labs go in `.github/workflows/`.

### Lab A: Trigger a workflow on pull requests with branch and path filters, and run it manually with workflow_dispatch

**Goal:** control exactly which pull requests start a workflow, and add a manual button.

**Part 1: Pull request trigger with filters**

1. Create a branch, for example `lab-pr-filters`.
2. Create `.github/workflows/pr-checks.yml`. Use this skeleton.

   ```yaml
   name: PR checks

   on:
     pull_request:
       branches: [ ________ ]        # the base branch of your repository
       paths:
         - '________/**'              # the folder with the application code
         - '.github/workflows/pr-checks.yml'
     workflow_dispatch:
       inputs:
         reason:
           description: Why are you running this manually?
           type: string
           default: manual test

   jobs:
     show-trigger:
       runs-on: ubuntu-latest
       steps:
         - name: Show what started this run
           env:
             REASON: ${{ inputs.reason }}
             HEAD_REF: ${{ github.head_ref }}
             BASE_REF: ${{ github.base_ref }}
           run: |
             echo "Event      : ${{ github.event_name }}"
             echo "Head branch: $HEAD_REF"
             echo "Base branch: $BASE_REF"
             echo "Reason     : $REASON"
   ```

3. Commit the file to your branch, push, and open a pull request to the base branch. The file is itself on the path list, so the pull request should start a run.

**Part 2: Prove the filters work**

4. In the same branch, change **only** a documentation file, such as `README.md`. Push. Check the Actions tab. **No new run** should appear for that push. Why not?
5. Now change a file inside the application folder. Push. A run appears.
6. Open the pull request and look at the **Checks** tab. Find your workflow.
7. Create a second branch and a pull request that targets a **different** base branch (or temporarily change the `branches` filter). Confirm that the workflow does not start.

| Change | Should it run? | Did it? |
| --- | --- | --- |
| Edit `README.md` only | No | |
| Edit a file in the application folder | Yes | |
| Edit `pr-checks.yml` itself | Yes | |
| Pull request to a branch not in `branches` | No | |

**Part 3: Run it manually**

8. `workflow_dispatch` buttons appear only for workflows that exist on the **default branch**. Merge your pull request (or ask your trainer), then open **Actions → PR checks → Run workflow**.
9. Pick a branch, type a reason, and run it.
10. Open the run. Compare `github.event_name` (`workflow_dispatch`) and the values of the head and base branch (empty for a manual run) with a pull request run.

**Check yourself**

- Why did editing `README.md` not trigger a run?
- Why is the `reason` input passed through `env`?
- If this workflow were a *required* check, what problem would the path filter cause?

<details>
<summary>Check your work (a possible solution)</summary>

```yaml
name: PR checks

on:
  pull_request:
    branches: [ master ]
    paths:
      - 'Demoappaz204/**'
      - '.github/workflows/pr-checks.yml'
  workflow_dispatch:
    inputs:
      reason:
        description: Why are you running this manually?
        type: string
        default: manual test

jobs:
  show-trigger:
    runs-on: ubuntu-latest
    steps:
      - name: Show what started this run
        env:
          REASON: ${{ inputs.reason }}
          HEAD_REF: ${{ github.head_ref }}
          BASE_REF: ${{ github.base_ref }}
        run: |
          echo "Event      : ${{ github.event_name }}"
          echo "Head branch: $HEAD_REF"
          echo "Base branch: $BASE_REF"
          echo "Reason     : $REASON"
```

</details>

### Lab B: Add a matrix build for two language versions and a conditional step

**Goal:** build the sample application with two .NET SDK versions, and run one step only in some cases.

**Steps**

1. Create `.github/workflows/matrix-build.yml` on a branch.
2. Complete the skeleton.

   ```yaml
   name: Matrix build

   on:
     push:
       branches: [ ________ ]
     workflow_dispatch:

   jobs:
     build:
       name: Build with .NET ${{ matrix.dotnet-version }}
       runs-on: ubuntu-latest
       timeout-minutes: 15
       strategy:
         fail-fast: ______
         matrix:
           dotnet-version: [ '________', '________' ]
       steps:
         - name: Check out the code
           uses: actions/checkout@v7

         - name: Set up .NET
           uses: actions/setup-dotnet@v5
           with:
             dotnet-version: ${{ matrix.dotnet-version }}

         - name: Show the SDK version
           run: dotnet --version

         - name: Build
           run: dotnet build ________.sln --configuration Release

         # Add a conditional step here (see the hints)
   ```

3. Choose two SDK versions that you want to prove, for example `8.0.x` and `9.0.x`.
4. Add **one** conditional step, using one of these ideas:
   - runs only for one matrix value: `if: matrix.dotnet-version == '9.0.x'`
   - runs only on the default branch: `if: github.ref == 'refs/heads/master'`
   - runs only when something failed: `if: failure()`
5. Commit and push. Open the run.
6. Look at the run graph. You should see **two jobs**, one for each version.
7. Open each job. In **Show the SDK version**, confirm the SDK matches the matrix value. Confirm that the conditional step ran in one job and was **skipped** in the other.

**Experiments**

- Set `fail-fast` to `true`, make the build fail on purpose (introduce a syntax error in a copy of the code), and compare what happens to the other matrix job with `fail-fast: false`.
- Add a second dimension, `os: [ ubuntu-latest, windows-latest ]`, and change `runs-on` to `${{ matrix.os }}`. How many jobs now appear? What does that do to cost?
- Use `exclude` to remove one combination.

**Hints**

- A matrix value in quotes is text. `'8.0.x'` is correct. Without quotes, YAML may read `8.0` as a number.
- If the build fails on one SDK only, that is a real compatibility finding, which is the point of a matrix.
- `if` conditions do not need `${{ }}`.

<details>
<summary>Check your work (a possible solution)</summary>

```yaml
name: Matrix build

on:
  push:
    branches: [ master ]
  workflow_dispatch:

jobs:
  build:
    name: Build with .NET ${{ matrix.dotnet-version }}
    runs-on: ubuntu-latest
    timeout-minutes: 15
    strategy:
      fail-fast: false
      matrix:
        dotnet-version: [ '8.0.x', '9.0.x' ]
    steps:
      - name: Check out the code
        uses: actions/checkout@v7

      - name: Set up .NET
        uses: actions/setup-dotnet@v5
        with:
          dotnet-version: ${{ matrix.dotnet-version }}

      - name: Show the SDK version
        run: dotnet --version

      - name: Build
        run: dotnet build Demoappaz204.sln --configuration Release

      - name: Only for SDK 9
        if: matrix.dotnet-version == '9.0.x'
        run: echo "This step runs only in the .NET 9 job"

      - name: Only on the default branch
        if: github.ref == 'refs/heads/master'
        run: echo "Running on the default branch"
```

If the solution file has a different name in your repository, change `Demoappaz204.sln`. This was written from the repository structure and has not been run for every SDK version, so a build failure on one SDK is possible and worth reading carefully.

</details>

### Lab C: Add a scheduled run and a concurrency group that cancels duplicate runs

**Goal:** see a schedule fire, and see an older run cancelled by a newer one.

**Part 1: Create the workflow**

1. Create `.github/workflows/schedule-concurrency.yml` on a branch.
2. Complete the skeleton.

   ```yaml
   name: Schedule and concurrency

   on:
     push:
       branches: [ ________ ]
     schedule:
       - cron: '__ __ * * *'          # minute and hour, in UTC (see step 3)
     workflow_dispatch:

   concurrency:
     group: ${{ github.workflow }}-${{ github.ref }}
     cancel-in-progress: ______

   jobs:
     slow-job:
       runs-on: ubuntu-latest
       timeout-minutes: 5
       steps:
         - name: Show the trigger
           run: |
             echo "Event: ${{ github.event_name }}"
             echo "Started at: $(date -u)"

         - name: Report that this was the scheduled run
           if: github.event_name == 'schedule'
           run: echo "::notice::This run was started by the schedule"

         - name: Pretend to do slow work
           run: sleep 90

         - name: Finished
           run: echo "Finished at $(date -u)"
   ```

3. **Work out the cron time.** Choose a time **10 to 15 minutes from now** and convert it to UTC. India Standard Time is UTC+05:30, so subtract 5 hours 30 minutes. Example: 14:40 IST is 09:10 UTC, written `10 9 * * *`. Remember that scheduled runs can start several minutes late.
4. Commit the file. Because scheduled workflows run **only from the default branch**, merge it into the default branch (or ask your trainer). A schedule on a feature branch never fires.

**Part 2: Watch duplicates being cancelled**

5. On a new branch, push a small change twice, **about 20 seconds apart**. The workflow has `sleep 90`, so the first run is still running when the second starts.
6. Open the Actions tab. The first run should end as **Cancelled**, and the second should finish.
7. Open the cancelled run and read its summary. Which message tells you why it was cancelled?
8. Change `cancel-in-progress` to `false`, push twice again, and compare. The second run **waits** instead of cancelling the first.

**Part 3: Wait for the schedule**

9. When the cron time passes, open the Actions tab. Find a run with the event **schedule**. Check the notice annotation.
10. If nothing has appeared 10 minutes after the scheduled time, check:
    - Is the file on the **default branch**?
    - Is the cron in **UTC**?
    - Is the workflow enabled, and is the repository active?

**Check yourself**

- Which setting prevents two pushes to the same branch from wasting minutes?
- Why would you use `cancel-in-progress: false` for a deployment?
- What does `timeout-minutes: 5` protect you from here?

**Stretch**

- Cancel duplicates only for pull requests: `cancel-in-progress: ${{ github.event_name == 'pull_request' }}`.
- Add a second `cron` entry and use `github.event.schedule` to print which one fired.
- Try the `timezone: 'Asia/Calcutta'` field next to the cron entry, and compare the result.
- Remove the schedule when the lab is finished, so that your repository does not keep running a job every day.

<details>
<summary>Check your work (a possible solution)</summary>

```yaml
name: Schedule and concurrency

on:
  push:
    branches: [ master ]
  schedule:
    - cron: '10 9 * * *'
  workflow_dispatch:

concurrency:
  group: ${{ github.workflow }}-${{ github.ref }}
  cancel-in-progress: true

jobs:
  slow-job:
    runs-on: ubuntu-latest
    timeout-minutes: 5
    steps:
      - name: Show the trigger
        run: |
          echo "Event: ${{ github.event_name }}"
          echo "Started at: $(date -u)"

      - name: Report that this was the scheduled run
        if: github.event_name == 'schedule'
        run: echo "::notice::This run was started by the schedule"

      - name: Pretend to do slow work
        run: sleep 90

      - name: Finished
        run: echo "Finished at $(date -u)"
```

Pushes to other branches do not match the `branches` filter, so to see duplicate cancelling on a feature branch, add that branch to the filter, or trigger with `workflow_dispatch` twice on the same branch.

</details>

> **Housekeeping.** Scheduled workflows keep running until you remove or disable them. After the lab, delete the `schedule:` block or disable the workflow from the Actions tab.

---

## 8. Reference: glossary, cheat sheet, self-check

### Glossary

| Term | Meaning |
| --- | --- |
| **Event** | Something that happens and can start a workflow |
| **Activity type** | A specific kind of an event, such as `opened` for `pull_request` |
| **Filter** | A rule on an event (branches, tags, paths) that limits when it starts the workflow |
| **`workflow_dispatch`** | The manual trigger, with optional inputs |
| **`schedule`** | A time-based trigger using cron, in UTC by default |
| **Cron** | A five-field time pattern: minute, hour, day of month, month, day of week |
| **`needs`** | The key that makes a job wait for other jobs |
| **Condition (`if`)** | An expression that decides whether a job or step runs |
| **Status check function** | `success()`, `failure()`, `always()`, `cancelled()` |
| **Matrix** | A set of values from which GitHub creates one job per combination |
| **Context** | An object with information, such as `github` or `matrix` |
| **Expression** | Text in `${{ ... }}` evaluated by GitHub |
| **Environment variable** | A named value that processes on the runner can read |
| **`GITHUB_ENV`** | A file used to set variables for later steps in the same job |
| **`GITHUB_OUTPUT`** | A file used to set step outputs |
| **Concurrency group** | A name that allows one running and one pending run at a time |
| **`cancel-in-progress`** | Setting that cancels the running run when a newer one arrives |
| **Timeout** | A limit on how long a job or step may run |

### Cheat sheet

```yaml
on:
  push:
    branches: [ main ]
    paths: [ 'src/**' ]
  pull_request:
    branches: [ main ]
  workflow_dispatch:
    inputs:
      reason:
        type: string
  schedule:
    - cron: '30 3 * * 1-5'          # UTC

concurrency:
  group: ${{ github.workflow }}-${{ github.ref }}
  cancel-in-progress: true

jobs:
  build:
    runs-on: ubuntu-latest
    timeout-minutes: 15
    strategy:
      fail-fast: false
      matrix:
        version: [ '8.0.x', '9.0.x' ]
    steps:
      - if: matrix.version == '9.0.x'
        run: echo "only for 9"
  deploy:
    needs: build
    if: github.ref == 'refs/heads/main'
    runs-on: ubuntu-latest
    steps:
      - run: echo "deploy"
```

| Need | Use |
| --- | --- |
| Only some branches | `branches`, `branches-ignore` |
| Only when some files change | `paths`, `paths-ignore` |
| Manual button with fields | `workflow_dispatch` with `inputs` |
| Every weekday at 09:00 IST | `cron: '30 3 * * 1-5'` (UTC) |
| Wait for another job | `needs` |
| Run a step even after a failure | `if: always()` or `if: failure()` |
| Several versions or platforms | `strategy.matrix` |
| Share a value with later steps | `$GITHUB_ENV` |
| Share a value with a later job | Step output, job `outputs`, `needs` |
| Cancel superseded runs | `concurrency` with `cancel-in-progress: true` |
| Stop hung jobs | `timeout-minutes` |

### Self-check

Answer without looking, then check below.

1. Which activity types start a `pull_request` workflow by default?
2. For `pull_request`, what does a `branches` filter match?
3. A workflow has both `branches: [main]` and `paths: ['src/**']`. A push to `main` changes only `README.md`. Does it run?
4. On which branch must a `schedule` workflow file exist, and what is the minimum interval?
5. Convert 18:00 IST to UTC.
6. By default, do jobs run in parallel or one after another? How do you change it?
7. A job `deploy` has `needs: [test, lint]`, and `lint` fails. What happens to `deploy`, and how could you make a different job run anyway?
8. What does `fail-fast: false` do?
9. A matrix has 3 operating systems and 2 SDK versions. How many jobs run?
10. What does `cancel-in-progress: true` do, and why would you avoid it for deployments?
11. What is the default maximum run time of a job on a GitHub-hosted runner, and why should you set `timeout-minutes` anyway?
12. Give two ways that filters, concurrency or timeouts reduce cost.

**Answers**

1. `opened`, `synchronize` and `reopened`.
2. The **base** (target) branch of the pull request.
3. No. `branches` and `paths` must **both** match, and `README.md` does not match `src/**`.
4. The **default branch**. The minimum interval is five minutes.
5. 12:30 UTC (subtract 5 hours 30 minutes). The cron expression is `30 12 * * *`.
6. In parallel. Use `needs` to make a job wait for others.
7. `deploy` is **skipped**, because a needed job did not succeed. A job that should run anyway can use an `if` with a status function, such as `if: ${{ always() }}` or a check of `needs.lint.result`.
8. It lets every matrix job finish, even when one fails, so you see every result. The default (`true`) cancels the remaining jobs after the first failure.
9. Six jobs (3 times 2), unless you use `exclude`.
10. It cancels a run that is in progress when a newer run for the same group arrives. For a deployment, stopping partway can leave the target half updated, so queue runs instead.
11. 360 minutes (6 hours). A hung job would keep consuming a runner and minutes for hours, so set a limit slightly above the normal duration.
12. For example: path and branch filters mean fewer runs, cancelling duplicates stops superseded runs early, and timeouts stop hung jobs from consuming minutes.

### Key takeaways

- The `on:` key decides **when** a workflow runs. Use **filters** so that it runs only when it should.
- `workflow_dispatch` gives a manual button with inputs. `schedule` uses cron in UTC from the default branch, with a five-minute minimum and possible delays.
- Jobs run in parallel unless they **need** each other. `if` conditions and status functions control what runs after a failure.
- A **matrix** turns one job definition into many. Use it for what you support, and watch the cost.
- `${{ }}` expressions are evaluated by GitHub before the shell runs. Pass user-controlled values through `env`.
- `concurrency` stops duplicate runs and `timeout-minutes` stops hung ones. Together with filters, they make pipelines faster and cheaper.
- A required check that is skipped by a path filter can block a pull request.

### Where to read more

- Events that trigger workflows: <https://docs.github.com/en/actions/reference/workflows-and-actions/events-that-trigger-workflows>
- Workflow syntax reference: <https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax>
- Manually running a workflow: <https://docs.github.com/en/actions/how-tos/manage-workflow-runs/manually-run-a-workflow>
- Contexts reference: <https://docs.github.com/en/actions/reference/workflows-and-actions/contexts>
- Variables reference: <https://docs.github.com/en/actions/reference/workflows-and-actions/variables>
- Actions billing and usage limits: <https://docs.github.com/en/actions/reference/usage-limits-billing-and-administration>
- GitHub Well-Architected: <https://wellarchitected.github.com/>
