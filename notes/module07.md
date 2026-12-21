# Reusable Workflows and Custom Actions: Student Notes (Module 07)

These notes cover the theory from Module 07. Use them to revise after the session and as a companion to the three labs. In Modules 05 and 06 you wrote a build workflow and a deployment workflow for one repository. A company has hundreds of repositories. This module is about how to write a pipeline **once**, review it **once**, improve it **once**, and let every repository use it.

GitHub Actions changes steadily. Limits, runtime versions and menu names move over time. Where something is likely to change, the notes say so, and the *Where to read more* section lists the official pages that stay current.

**What this module covers**

1. Reusable workflows with `workflow_call`, inputs, outputs and secrets
2. Composite actions, and JavaScript and container actions at a glance
3. Starter workflows and the organisation `.github` repository
4. Versioning and sharing internal actions
5. Well-Architected Framework considerations: operational excellence and cost optimisation through one shared, reviewed pipeline instead of copies
6. Lab companion for the three labs

**Contents**

- [1. The problem: copies drift](#1-the-problem-copies-drift)
- [2. Reusable workflows](#2-reusable-workflows)
- [3. Custom actions](#3-custom-actions)
- [4. Starter workflows and the organisation .github repository](#4-starter-workflows-and-the-organisation-github-repository)
- [5. Versioning and sharing internal actions](#5-versioning-and-sharing-internal-actions)
- [6. Well-Architected considerations](#6-well-architected-considerations)
- [7. Lab companion](#7-lab-companion)
- [8. Reference: glossary, cheat sheet, self-check](#8-reference-glossary-cheat-sheet-self-check)

---

## 1. The problem: copies drift

Imagine 200 repositories, each with its own copy of the same build workflow.

- A security fix, such as pinning an action to a safe version, must be made **200 times**.
- Some copies are updated, some are forgotten. After a few months, no two are quite the same.
- Nobody can say which repositories follow the company standard.
- A new team copies an old, outdated example from another repository.

This is called **configuration drift**, and it is the main reason for this module. GitHub gives you four tools to reuse automation, and one more to help people start.

| Tool | What you reuse | Where it is used | Defined in |
| --- | --- | --- | --- |
| **Reusable workflow** | A whole workflow: one or more **jobs**, with their own runners | Called by a **job** in another workflow, with `uses:` | A workflow file with the `workflow_call` trigger |
| **Composite action** | A sequence of **steps** | Used as a **step** inside a job | An `action.yml` file with `using: composite` |
| **JavaScript action** | A program written in JavaScript | Used as a step | An `action.yml` plus code |
| **Container action** | A program packaged as a Docker image | Used as a step (Linux runners) | An `action.yml` plus a Dockerfile |
| **Starter workflow** | A **template** that people copy to begin with | Chosen when creating a new workflow | A file in the organisation's `.github` repository |

```mermaid
flowchart TD
    Q{What do you want<br/>to reuse?} --> A{A whole pipeline<br/>with its own jobs?}
    A -- yes --> RW[Reusable workflow]
    A -- no --> B{A few steps<br/>inside a job?}
    B -- yes --> C{Needs more than shell<br/>and other actions?}
    C -- no --> CA[Composite action]
    C -- "yes, rich logic" --> JS[JavaScript action]
    C -- "yes, special tools" --> DK[Container action]
    B -- no --> D{Help people start<br/>a new workflow?}
    D -- yes --> SW[Starter workflow]
```

A useful rule: **reuse the pipeline with a reusable workflow, and reuse the building blocks inside it with actions.** Starter workflows then make the standard pipeline the easy default for new repositories.

---

## 2. Reusable workflows

A **reusable workflow** is a normal workflow file that can also be **called** by other workflows. The workflow that calls it is the **caller**. The workflow being called is the **called** workflow.

```mermaid
flowchart LR
    subgraph Caller[Caller workflow in repository A]
        CJ[Job: build<br/>uses: org/shared/.github/workflows/dotnet-build.yml@v1<br/>with: inputs<br/>secrets: values]
    end
    subgraph Called[Called workflow in the shared repository]
        J1[Jobs and steps<br/>runs-on: ubuntu-latest]
    end
    CJ -- inputs and secrets --> J1
    J1 -- outputs --> CJ
```

### Making a workflow callable: `workflow_call`

Add the `workflow_call` trigger under `on:`. It declares what the workflow accepts and returns.

```yaml
name: Reusable .NET build

on:
  workflow_call:
    inputs:
      solution:
        description: Path of the solution file
        type: string
        required: true
      dotnet-version:
        description: SDK version to install
        type: string
        required: false
        default: '8.0.x'
      configuration:
        description: Build configuration
        type: string
        required: false
        default: Release
      run-tests:
        description: Run the tests after the build
        type: boolean
        required: false
        default: true
    secrets:
      NUGET_TOKEN:
        description: Token for a private NuGet feed
        required: false
    outputs:
      version-label:
        description: Version label for this build
        value: ${{ jobs.build.outputs.version-label }}

permissions:
  contents: read

jobs:
  build:
    runs-on: ubuntu-latest
    timeout-minutes: 20
    outputs:
      version-label: ${{ steps.label.outputs.version-label }}
    steps:
      - name: Check out the code
        uses: actions/checkout@v7

      - name: Set up .NET
        uses: actions/setup-dotnet@v5
        with:
          dotnet-version: ${{ inputs.dotnet-version }}

      - name: Restore
        env:
          SOLUTION: ${{ inputs.solution }}
          NUGET_TOKEN: ${{ secrets.NUGET_TOKEN }}
        run: dotnet restore "$SOLUTION"

      - name: Build
        env:
          SOLUTION: ${{ inputs.solution }}
          CONFIGURATION: ${{ inputs.configuration }}
        run: dotnet build "$SOLUTION" --configuration "$CONFIGURATION" --no-restore

      - name: Test
        if: inputs.run-tests
        env:
          SOLUTION: ${{ inputs.solution }}
          CONFIGURATION: ${{ inputs.configuration }}
        run: dotnet test "$SOLUTION" --configuration "$CONFIGURATION" --no-build

      - name: Make a version label
        id: label
        run: echo "version-label=${GITHUB_SHA::7}-${GITHUB_RUN_NUMBER}" >> "$GITHUB_OUTPUT"
```

**The three kinds of declaration**

| Section | Purpose | Notes |
| --- | --- | --- |
| `inputs` | Values the caller passes with `with:` | Types: `string`, `number`, `boolean`. A name, description, `required` and `default` for each. Read with `${{ inputs.NAME }}`. |
| `secrets` | Secrets the caller passes | Declared by name. Read with `${{ secrets.NAME }}`. The caller must hand them over explicitly (or use `secrets: inherit`). |
| `outputs` | Values returned to the caller | Each output's `value` points to a **job output** of the called workflow, as in `jobs.build.outputs.version-label`. |

### Calling a reusable workflow

A reusable workflow is called from a **job**, using `uses:` instead of `runs-on:` and `steps:`.

```yaml
name: CI

on:
  pull_request:
    branches: [ master ]

permissions:
  contents: read

jobs:
  build:
    uses: OWNER/shared-workflows/.github/workflows/dotnet-build.yml@v1
    with:
      solution: Demoappaz204.sln
      dotnet-version: '8.0.x'
    secrets:
      NUGET_TOKEN: ${{ secrets.NUGET_TOKEN }}

  report:
    needs: build
    runs-on: ubuntu-latest
    steps:
      - name: Show the output
        run: echo "Built version ${{ needs.build.outputs.version-label }}"
```

**Where the workflow can be**

| Reference | Meaning |
| --- | --- |
| `./.github/workflows/dotnet-build.yml` | A workflow **in the same repository**, at the commit being run. No version suffix. |
| `OWNER/REPOSITORY/.github/workflows/dotnet-build.yml@REF` | A workflow in **another repository**. `REF` is a tag, a branch or a full commit SHA. The `@REF` is **required**. |

**Rules to remember**

- A job that calls a reusable workflow has **only** `uses`, `with`, `secrets`, `needs`, `if`, `permissions`, `strategy` and similar job-level keys. It cannot also have `steps` or `runs-on`. The called workflow decides its own runners.
- The caller reads outputs through `needs.JOB.outputs.NAME`, like any other job.
- **`github` context is the caller's.** `github.repository`, `github.ref` and `github.sha` describe the **caller**. So `actions/checkout` inside the called workflow checks out the **caller's** code, which is exactly what you want from a shared build.
- **`env` is not shared.** Variables set at the caller's workflow level are not passed in. Pass values as inputs.
- **Permissions can only go down.** The called workflow can use at most the permissions the caller granted. Grant what the called workflow needs in the caller (or the called job), and no more.
- **Secrets are not passed automatically.** List them under `secrets:`. With `secrets: inherit`, the caller passes all its secrets to a called workflow **in the same organisation or enterprise**. It is convenient, but it hands over everything. Prefer explicit lists for sensitive workflows.
- **Limits.** You can nest reusable workflows up to ten levels, and call up to 50 unique reusable workflows from one workflow run. Check the current documentation, because these limits have increased over time.
- A workflow can have both `workflow_call` and other triggers (`push`, `workflow_dispatch`) in the same `on:` block. Then it is both a reusable workflow and a normal one.
- **Environments and secrets still work.** A job inside a called workflow can use `environment:`. Environment protection rules apply.
- **Matrix.** A caller job can use `strategy.matrix` to call the same reusable workflow several times with different inputs.

### Who may use it

| Where the called workflow lives | Who can call it |
| --- | --- |
| A **public** repository | Anyone |
| A **private or internal** repository | Only repositories that have been given access. In the called repository, open **Settings → Actions → General → Access** and allow access from repositories in your organisation (or enterprise). |

The caller's own Actions settings must also **allow** the action or workflow, if your organisation uses an allow-list (section 5).

### Reusable workflow or composite action?

Both reduce duplication, but they work at different levels.

| | **Reusable workflow** | **Composite action** |
| --- | --- | --- |
| **Reuses** | Whole jobs | Steps within a job |
| **Appears as** | A job (or several) in the run, each with its own runner | One step in the caller's job |
| **Runner** | Chooses its own with `runs-on` | Uses the caller job's runner |
| **Secrets** | Can use the `secrets` context | Cannot read `secrets` directly. Pass them as inputs. |
| **Several jobs, `needs`, matrix, environments** | Yes | No |
| **Logs** | Each step is visible in the job log | The steps are grouped under the one composite step |
| **Nesting** | Up to ten levels | Composite actions can use other actions |
| **Best for** | The shared company pipeline | A common sequence of steps used in many pipelines |

---

## 3. Custom actions

An **action** is a reusable unit that a workflow step runs with `uses:`. You have used many from the Marketplace. You can also write your own. Every action is described by a metadata file, `action.yml` (or `action.yaml`), at the root of the action's folder.

### Metadata

```yaml
name: Build .NET solution                # shown in the log
description: Set up .NET, restore and build a solution
author: Platform Engineering             # optional

inputs:
  solution:
    description: Path of the solution file
    required: true
  configuration:
    description: Build configuration
    required: false
    default: Release

outputs:
  duration-seconds:
    description: How many seconds the build took
    value: ${{ steps.build.outputs.duration-seconds }}

runs:
  using: composite
  steps:
    # ...
```

- **`inputs`** are read inside the action as `${{ inputs.NAME }}` (and, for JavaScript and container actions, as environment variables named `INPUT_NAME`).
- **`outputs`** are values the caller can read with `${{ steps.ID.outputs.NAME }}`.
- **`runs`** says what type of action it is and how it starts.
- Optional `branding` (icon and colour) matters only for the Marketplace.

### The three types

| | **Composite** | **JavaScript** | **Container (Docker)** |
| --- | --- | --- | --- |
| `runs.using` | `composite` | A Node.js version, such as `node24` | `docker` |
| Written in | YAML steps (shell commands and other actions) | JavaScript or TypeScript | Any language, in a Docker image |
| Runs on | Any runner | Any runner (Linux, Windows, macOS) | **Linux runners only** |
| Start-up | Immediate | Fast | Slower: the image must be built or pulled |
| Control over environment | The runner's tools | The runner and Node.js | **Full**: you choose the operating system and tools in the image |
| Best for | Bundling a few existing steps | Logic that needs APIs, parsing, or speed, and the official toolkit | A tool with special dependencies, or a specific language runtime |
| Effort | Lowest | Medium: needs a build and committed output | Medium |

### Composite actions

A composite action is the easiest to write and often the most useful inside a company.

```yaml
name: Build .NET solution
description: Set up .NET, restore and build a solution

inputs:
  solution:
    description: Path of the solution file
    required: true
  dotnet-version:
    description: SDK version to install
    required: false
    default: '8.0.x'
  configuration:
    description: Build configuration
    required: false
    default: Release

outputs:
  duration-seconds:
    description: How many seconds restore and build took
    value: ${{ steps.build.outputs.duration-seconds }}

runs:
  using: composite
  steps:
    - name: Set up .NET
      uses: actions/setup-dotnet@v5
      with:
        dotnet-version: ${{ inputs.dotnet-version }}

    - name: Restore and build
      id: build
      shell: bash
      env:
        SOLUTION: ${{ inputs.solution }}
        CONFIGURATION: ${{ inputs.configuration }}
      run: |
        start=$(date +%s)
        dotnet restore "$SOLUTION"
        dotnet build "$SOLUTION" --configuration "$CONFIGURATION" --no-restore
        echo "duration-seconds=$(( $(date +%s) - start ))" >> "$GITHUB_OUTPUT"
```

Using it from a workflow:

```yaml
jobs:
  build:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v7

      - name: Build
        id: build
        uses: ./.github/actions/dotnet-build
        with:
          solution: Demoappaz204.sln

      - name: Show the duration
        run: echo "Took ${{ steps.build.outputs.duration-seconds }} seconds"
```

**Rules to remember**

- **Every `run:` step in a composite action needs `shell:`** (for example `shell: bash`). Unlike a normal workflow step, there is no default.
- **`uses:` steps** inside a composite action are allowed. That is how you bundle setup actions with commands.
- **Secrets are not available** as `secrets.NAME` inside a composite action. The caller passes what is needed as **inputs**.
- **`github.action_path`** gives the folder where the action's own files are stored. Use it to run scripts that ship with the action.
- **Check out first.** When the action is in the same repository as the workflow (`./.github/actions/NAME`), the workflow must run `actions/checkout` **before** it, because the action's files are in the repository.
- **Steps inside a composite action are shown inside one step** of the caller's log, so keep step names clear and use `::group::` for readability.
- **Treat inputs as untrusted text.** Pass them through `env:` as shown, not directly inside `run:` (Module 04 and Module 08).

**Where to store an action**

| Location | How to use it | Good for |
| --- | --- | --- |
| In the same repository, `.github/actions/NAME/action.yml` | `uses: ./.github/actions/NAME` (after checkout) | An action used only by this repository |
| In its own repository, at the root | `uses: OWNER/REPOSITORY@v1` | An action shared across the company |
| In a folder of a shared repository | `uses: OWNER/REPOSITORY/path/to/action@v1` | Several small actions in one internal repository |

### JavaScript actions, at a glance

A JavaScript action runs a Node.js program directly on the runner.

```yaml
name: Label by size
description: Label a pull request by the number of changed lines
inputs:
  token:
    description: Token used to call the GitHub API
    required: true
runs:
  using: node24
  main: dist/index.js
```

- The `using` value names the **Node.js runtime** that runs the action. GitHub has retired older runtimes. **Node 20 is no longer available on GitHub-hosted runners (September 2026)**, and runners now use Node 24 for JavaScript actions. When you maintain a JavaScript action, set `using: node24` and publish a new release.
- Use the official **toolkit** packages, `@actions/core` (inputs, outputs, logging) and `@actions/github` (API access).
- Commit the **compiled and bundled** output (the `dist/` folder), because the runner does not run `npm install` for an action.
- Fast to start and cross-platform. Good for logic that is awkward in shell: parsing, API calls and complex conditions.
- Needs a development process of its own: tests, a build step and a release. Do not choose it unless composite is not enough.

### Container actions, at a glance

A container action runs inside a Docker container that you define.

```yaml
name: Run the company scanner
description: Runs an internal scanning tool
inputs:
  path:
    description: Folder to scan
    required: false
    default: '.'
runs:
  using: docker
  image: Dockerfile
  args:
    - ${{ inputs.path }}
```

- **Linux runners only.** Windows and macOS runners cannot run Docker container actions.
- You control the whole environment, which suits tools that need specific system libraries or languages.
- Starts slower, because the image must be built or pulled each time. Pointing `image` at a **prebuilt image** in a registry (`docker://ghcr.io/...`) is faster than building the Dockerfile on every run.
- The container is isolated from the runner's installed tools, and file access follows the mounted workspace.

### Which to choose

1. Can you express it as **existing actions and shell commands**? Write a **composite action**. This is the right answer most of the time.
2. Does it need **rich logic, API calls, or must run quickly on any operating system**? Write a **JavaScript action**.
3. Does it need a **special environment** that the runner does not have? Write a **container action**.

---

## 4. Starter workflows and the organisation .github repository

### Starter workflows

A **starter workflow** (also called a workflow template) is a template that people can pick when they add a workflow to a repository. GitHub provides many, such as "Dotnet" and "Node.js". Your organisation can offer its own.

When a developer opens **Actions → New workflow**, the organisation's starter workflows appear in a section named after the organisation. Choosing one creates a **copy** of the file in the developer's repository, and the developer can edit it before committing.

A starter workflow is a **starting point**, not a link. After it is copied, later changes to the template do not reach existing repositories. That is why the best starter workflows are **very short and call a reusable workflow**. The standard logic stays in one place (the reusable workflow), and the starter only wires it up.

```mermaid
flowchart LR
    subgraph Org[Organisation]
        ST[Starter workflow<br/>in .github repository]
        RW[Reusable workflow<br/>in shared-workflows repository]
    end
    ST -- copied once --> R1[Repository 1<br/>small caller workflow]
    ST -- copied once --> R2[Repository 2<br/>small caller workflow]
    R1 -- calls on every run --> RW
    R2 -- calls on every run --> RW
```

### The organisation `.github` repository

Every organisation can have a repository named exactly **`.github`**. GitHub treats it specially.

| What you put there | Effect |
| --- | --- |
| `workflow-templates/` folder | Starter workflows for the whole organisation |
| `profile/README.md` | The organisation's public profile page |
| Default community health files: `CONTRIBUTING.md`, `CODE_OF_CONDUCT.md`, `SECURITY.md`, `SUPPORT.md`, issue and pull request templates | Used as defaults by repositories that do not have their own |
| Custom agents and instructions for Copilot (Module 02) | Organisation-wide defaults |

> **Important.** For starter workflows, the `.github` repository must be **public**. Everything in it, including the workflow files, is therefore visible to the world. Never put internal system names, secrets, account numbers or sensitive logic in a starter workflow. Keep that in a **private or internal** repository, in a reusable workflow, and let the public starter workflow only *call* it. Starter workflows are also not available for Enterprise Managed Users, because they depend on a public repository. Check your organisation's type before you plan.

### Creating a starter workflow

In the organisation's `.github` repository, create a `workflow-templates` folder with **two files that share a name**.

```text
.github/                         (the repository, named ".github")
└── workflow-templates/
    ├── dotnet-ci.yml            the workflow file
    └── dotnet-ci.properties.json   the description shown in the list
```

**The workflow file**

```yaml
name: .NET CI (company standard)

on:
  push:
    branches: [ $default-branch ]
  pull_request:
    branches: [ $default-branch ]

permissions:
  contents: read

jobs:
  build:
    uses: YOUR-ORG/shared-workflows/.github/workflows/dotnet-build.yml@v1
    with:
      solution: YourSolution.sln        # replace with the path of your solution
```

- `$default-branch` is a placeholder. When someone uses the template, GitHub replaces it with that repository's actual default branch name.
- `YOUR-ORG` must be replaced with your real organisation name before you publish the template. A template cannot look this up for itself.

**The metadata file** `dotnet-ci.properties.json`

```json
{
  "name": ".NET CI (company standard)",
  "description": "Build and test a .NET solution using the company's shared, reviewed pipeline.",
  "iconName": "octicon check-circle",
  "categories": ["C#"],
  "filePatterns": ["\\.sln$"]
}
```

| Field | Meaning |
| --- | --- |
| `name` | Required. Shown in the list. |
| `description` | Required. Shown under the name. |
| `iconName` | Optional. The name of an SVG file in `workflow-templates` (without the extension), or an Octicon written as `octicon NAME`. |
| `categories` | Optional. Language or technology names. A repository whose languages match sees the template higher up. |
| `filePatterns` | Optional. Regular expressions. The template is suggested when a file in the repository's root matches. |

After you commit to the default branch, the template appears for organisation members who can create workflows. It can take a short while to show up.

### Starter workflows and rules

A starter workflow is a **suggestion**. Nothing forces a team to use it, or to keep it unchanged after copying. To **enforce** a standard check, organisations can use **organisation rulesets** to require a workflow to pass before merging (available on supported plans, Module 05), together with required status checks and code owners on `.github/workflows/`.

---

## 5. Versioning and sharing internal actions

A shared workflow or action is a **product** with many users. Changing it can break every repository that depends on it. Version it like one.

### Referencing a version

```yaml
uses: org/shared-workflows/.github/workflows/dotnet-build.yml@v1        # a major tag
uses: org/shared-workflows/.github/workflows/dotnet-build.yml@v1.4.2    # an exact release tag
uses: org/shared-workflows/.github/workflows/dotnet-build.yml@3f9c2ab... # a full commit SHA
uses: org/shared-workflows/.github/workflows/dotnet-build.yml@main      # a branch (risky)
```

| Reference | Behaviour | Use when |
| --- | --- | --- |
| **Branch** (`@main`) | Always the latest. Changes arrive immediately, whether tested or not. | Only for experiments |
| **Major tag** (`@v1`) | Follows the newest `v1.x.y`. Gets fixes automatically, and breaking changes need a new major version. | The usual choice for **trusted internal** workflows |
| **Exact tag** (`@v1.4.2`) | Fixed until the consumer changes it | When repeatability matters more than automatic fixes |
| **Commit SHA** | Cannot be moved or changed | **Third-party** actions, and the highest-assurance pipelines |

### Release with semantic versioning

Use **MAJOR.MINOR.PATCH**.

| Change | Version step | Example |
| --- | --- | --- |
| A fix that does not change behaviour for callers | Patch (`1.4.1` to `1.4.2`) | Fix a typo in a log message |
| A new optional input or output, with a default | Minor (`1.4.2` to `1.5.0`) | Add an optional `run-tests` input |
| A removed or renamed input, a new required input, or changed behaviour | **Major** (`1.5.0` to `2.0.0`) | Rename `solution` to `project` |

```mermaid
flowchart LR
    A[v1.0.0] --> B[v1.1.0] --> C[v1.2.0] --> D[v2.0.0]
    T1[floating tag v1] -.moves to.-> C
    T2[floating tag v2] -.moves to.-> D
```

A **floating major tag** (`v1`) is a tag that you move forward each time you release a new `v1.x.y`. Consumers who use `@v1` get fixes with no change on their side. Move it deliberately, as part of the release.

```text
git tag -a v1.2.0 -m "Release 1.2.0"
git tag -f -a v1 -m "Move v1 to 1.2.0"
git push origin v1.2.0
git push --force origin v1
```

If your organisation protects tags with a ruleset, allow the release team to update `v*` tags. Automating this in a release workflow is common.

**Make changes safe for callers**

- Give **new inputs a default**, so existing callers keep working.
- **Add outputs freely**, because nobody is forced to read them.
- Never **remove or rename** an input, or change what it means, inside a major version.
- Deprecate first (print a warning from the workflow), then remove in the next major version.
- Keep a **CHANGELOG** and release notes (`gh release create v1.2.0 --generate-notes`).

### Protect the shared repository

A mistake in a shared workflow is a mistake in every pipeline. Treat the repository as critical.

- **Branch protection or a ruleset** on the default branch: pull requests only, required reviews, required status checks.
- **Code owners** (`CODEOWNERS`) so the platform team must review every change.
- **Tests** for the shared workflow: a small repository or a workflow in the same repository that calls it (`uses: ./.github/workflows/...`) with sample inputs, run on every pull request.
- **Least-privilege `permissions`** at the top of the shared workflow.
- **Pinned third-party actions** inside it, so every consumer benefits.
- **Restrict who can create tags**, because a tag is what consumers trust.

### Sharing scope

| Scope | How |
| --- | --- |
| **One repository** | Keep the workflow or action in that repository and call it with `./...` |
| **Your organisation** | Put it in a **private or internal repository** (such as `shared-workflows`), and under **Settings → Actions → General → Access** allow access from repositories in the organisation |
| **Several organisations in an enterprise** | The same, with access set to the enterprise |
| **Everyone** | A **public** repository. Actions can also be published to the Marketplace. Never do this for internal logic. |

### Controlling which actions may run

Organisation and enterprise owners can control what runs through **Settings → Actions → General**.

- Allow **all** actions, or only actions **created by your organisation**, or those plus **GitHub-created** and **verified creator** actions.
- Provide an **allow-list** of specific actions and reusable workflows. Entries can be exact references or patterns, and can require a specific commit SHA.
- This is the control that stops a developer from adding an unreviewed third-party action to a pipeline.

### Keeping consumers up to date

References to actions and reusable workflows are **dependencies**. **Dependabot version updates** for the `github-actions` ecosystem (Module 08) open pull requests when a newer version of an action or reusable workflow is released, so consumers upgrade through review, not by surprise.

---

## 6. Well-Architected considerations

This module's two pillars from the outline are **operational excellence** and **cost optimisation**. They come from the cloud providers' well-architected frameworks. GitHub's own Well-Architected Framework has five pillars: Productivity, Collaboration, Application Security, Governance and Architecture. The ideas in this module sit mainly in *Productivity*, *Governance* and *Architecture*.

### The central idea

**One shared, reviewed pipeline, instead of many copies.**

### Operational excellence

| Principle | How shared pipelines deliver it |
| --- | --- |
| **Consistency** | Every repository runs the same steps in the same order. The auditor has one pipeline to understand. |
| **Fix once, fix everywhere** | A security fix or a runner upgrade is made in one place and released with one new tag. |
| **Review once, with the right people** | The platform and security teams review the shared workflow. Application teams do not each re-invent and re-review it. |
| **Small callers, easy to read** | A caller workflow of ten lines is easy to understand and hard to get wrong. |
| **Lower cognitive load** | Developers configure inputs instead of writing YAML. New repositories start from a starter workflow. |
| **Safe change management** | Versioning, release notes and tests for the shared workflow mean change is deliberate and traceable. |
| **Visible adoption** | Dependency graph and search show which repositories use which version, so you can drive upgrades. |
| **Clear ownership** | One team owns the shared pipeline and is accountable for it. |

### Cost optimisation

| Principle | How shared pipelines deliver it |
| --- | --- |
| **Less engineering time** | Teams stop writing and debugging the same pipeline. The time saved is usually the largest saving. |
| **Optimised once** | Caching, parallel jobs, timeouts, concurrency and right-sized runners (Modules 04 and 05) are built into the shared workflow, so every repository benefits. |
| **Fewer wasted runs** | The shared workflow includes `concurrency` and sensible triggers, so duplicate runs are cancelled everywhere. |
| **Standard runner choices** | A shared workflow prevents each team from picking an expensive runner by habit. |
| **Cheaper maintenance** | Fewer unique files means fewer places to find and fix problems. |
| **Cheaper audits** | Evidence for control testing is the same across all repositories. |

### Trade-offs to manage

| Risk | Mitigation |
| --- | --- |
| **A bad change breaks everyone** | Versioned releases, tests, required reviews, and consumers who pin versions |
| **A bottleneck on the platform team** | Clear contribution guidelines, inputs for common variations, an inner-source model with pull requests from other teams |
| **Too rigid** | Offer well-chosen **inputs**, and let teams that really need something different write their own workflow, and review it |
| **Over-abstraction** | Do not make a reusable workflow for something used in one place. Wait until you have the second or third case. |
| **Hidden complexity** | Document every input and output, and give examples in the repository's README |

---

## 7. Lab companion

Your trainer will say which organisation and repositories you use. Replace `YOUR-ORG` and `OWNER` with the real names. The examples assume the course's .NET sample repository: solution `Demoappaz204.sln`, default branch `master`.

**You will need**

- A GitHub **organisation** where you can create repositories (Labs A and C).
- **Admin** access to create repositories and change Actions settings.
- Two repositories that can call the shared workflow in Lab A. The course repository is one. Any second .NET repository, or a copy of it, is the other.

### Lab A: Convert the build workflow into a reusable workflow and call it from two repositories

**Goal:** one build workflow in a central repository, called by two others.

**Part 1: Create the shared repository**

1. In your organisation, create a repository named **`shared-workflows`**. Your trainer will tell you whether it should be **internal**, **private** or **public**.
2. If it is **private or internal**, open **Settings → Actions → General → Access** and choose the option that allows access from repositories in your organisation. Without this, callers cannot use it.
3. Create the file `.github/workflows/dotnet-build.yml` in the **default branch**. Use this skeleton.

   ```yaml
   name: Reusable .NET build

   on:
     workflow_call:
       inputs:
         solution:
           description: Path of the solution file
           type: ________
           required: true
         dotnet-version:
           description: SDK version to install
           type: string
           required: false
           default: '8.0.x'
         run-tests:
           description: Run the tests after the build
           type: boolean
           required: false
           default: ________
       outputs:
         version-label:
           description: Version label for this build
           value: ${{ jobs.build.outputs.________ }}

   permissions:
     contents: read

   jobs:
     build:
       runs-on: ubuntu-latest
       timeout-minutes: 20
       outputs:
         version-label: ${{ steps.label.outputs.version-label }}
       steps:
         - name: Check out the code
           uses: actions/checkout@v7

         - name: Set up .NET
           uses: actions/setup-dotnet@v5
           with:
             dotnet-version: ${{ inputs.dotnet-version }}

         - name: Restore
           env:
             SOLUTION: ${{ inputs.solution }}
           run: dotnet restore "$SOLUTION"

         - name: Build
           env:
             SOLUTION: ${{ inputs.solution }}
           run: dotnet build "$SOLUTION" --configuration Release --no-restore

         - name: Test
           if: ________
           env:
             SOLUTION: ${{ inputs.solution }}
           run: dotnet test "$SOLUTION" --configuration Release --no-build

         - name: Make a version label
           id: label
           run: echo "version-label=${GITHUB_SHA::7}-${GITHUB_RUN_NUMBER}" >> "$GITHUB_OUTPUT"
   ```

4. **Tag a release.** On the **Releases** page, create a release with the tag `v1.0.0` on the default branch. Then create (or move) a second tag, `v1`, on the same commit. You can do this on the command line:

   ```text
   git tag -a v1.0.0 -m "First release"
   git tag -a v1 -m "Major version 1"
   git push origin v1.0.0 v1
   ```

**Part 2: Call it from the first repository**

5. In the course repository, create a branch and the file `.github/workflows/ci-shared.yml`.

   ```yaml
   name: CI (shared pipeline)

   on:
     pull_request:
       branches: [ ________ ]

   permissions:
     contents: read

   jobs:
     build:
       uses: ________/shared-workflows/.github/workflows/dotnet-build.yml@________
       with:
         solution: Demoappaz204.sln

     report:
       needs: build
       runs-on: ubuntu-latest
       steps:
         - name: Show the build label
           run: echo "Built ${{ needs.build.outputs.version-label }}"
   ```

6. Open a pull request. In the run, find the **build** job. Notice that the steps of the shared workflow appear inside it, and that the checkout fetched **this** repository's code.

**Part 3: Call it from the second repository**

7. In a second repository, create the same caller file, changing only the `with:` values (for example the solution name). **No build logic is copied.**
8. Confirm both repositories run the same shared steps.

**Part 4: Change it in one place**

9. In `shared-workflows`, add a new **optional** input `configuration` (default `Release`) and use it in the build step. Merge through a pull request.
10. Release it as `v1.1.0` and **move the `v1` tag** to the new commit.
11. Re-run the workflow in **both** callers. Both now use the new version without any change in their own repositories. This is the benefit of the shared pipeline.
12. Now try to introduce a **breaking change** (rename `solution` to `project`) on a branch. Which callers would break? What version number would this release need?

**Check yourself**

- Why can the called workflow not use `runs-on` in the caller's job?
- Which repository's code does `actions/checkout` fetch inside the shared workflow?
- Why is `@v1` a better reference than `@master` for a shared workflow?
- What is the difference between a **minor** and a **major** release for callers?

<details>
<summary>Check your work (a possible solution)</summary>

The shared workflow in `shared-workflows`:

```yaml
name: Reusable .NET build

on:
  workflow_call:
    inputs:
      solution:
        description: Path of the solution file
        type: string
        required: true
      dotnet-version:
        description: SDK version to install
        type: string
        required: false
        default: '8.0.x'
      run-tests:
        description: Run the tests after the build
        type: boolean
        required: false
        default: true
    outputs:
      version-label:
        description: Version label for this build
        value: ${{ jobs.build.outputs.version-label }}

permissions:
  contents: read

jobs:
  build:
    runs-on: ubuntu-latest
    timeout-minutes: 20
    outputs:
      version-label: ${{ steps.label.outputs.version-label }}
    steps:
      - name: Check out the code
        uses: actions/checkout@v7

      - name: Set up .NET
        uses: actions/setup-dotnet@v5
        with:
          dotnet-version: ${{ inputs.dotnet-version }}

      - name: Restore
        env:
          SOLUTION: ${{ inputs.solution }}
        run: dotnet restore "$SOLUTION"

      - name: Build
        env:
          SOLUTION: ${{ inputs.solution }}
        run: dotnet build "$SOLUTION" --configuration Release --no-restore

      - name: Test
        if: inputs.run-tests
        env:
          SOLUTION: ${{ inputs.solution }}
        run: dotnet test "$SOLUTION" --configuration Release --no-build

      - name: Make a version label
        id: label
        run: echo "version-label=${GITHUB_SHA::7}-${GITHUB_RUN_NUMBER}" >> "$GITHUB_OUTPUT"
```

The caller (replace `YOUR-ORG`):

```yaml
name: CI (shared pipeline)

on:
  pull_request:
    branches: [ master ]

permissions:
  contents: read

jobs:
  build:
    uses: YOUR-ORG/shared-workflows/.github/workflows/dotnet-build.yml@v1
    with:
      solution: Demoappaz204.sln

  report:
    needs: build
    runs-on: ubuntu-latest
    steps:
      - name: Show the build label
        run: echo "Built ${{ needs.build.outputs.version-label }}"
```

If the course solution has no test project, `run-tests: false` avoids a pointless step. If a call fails with "workflow was not found" or "not accessible", check the **Access** setting of the shared repository, the spelling of the path, and that the tag exists.

</details>

### Lab B: Create a composite action for a common step and use it in a workflow

**Goal:** package a sequence of steps that many workflows repeat, and use it like any other action.

**Steps**

1. In the course repository, on a branch, create the file `.github/actions/dotnet-build/action.yml`. Complete the skeleton.

   ```yaml
   name: Build .NET solution
   description: Set up .NET, restore and build a solution

   inputs:
     solution:
       description: Path of the solution file
       required: ________
     dotnet-version:
       description: SDK version to install
       required: false
       default: '8.0.x'
     configuration:
       description: Build configuration
       required: false
       default: Release

   outputs:
     duration-seconds:
       description: How many seconds restore and build took
       value: ${{ steps.build.outputs.duration-seconds }}

   runs:
     using: ________
     steps:
       - name: Set up .NET
         uses: actions/setup-dotnet@v5
         with:
           dotnet-version: ${{ inputs.dotnet-version }}

       - name: Restore and build
         id: build
         shell: ________
         env:
           SOLUTION: ${{ inputs.solution }}
           CONFIGURATION: ${{ inputs.configuration }}
         run: |
           start=$(date +%s)
           dotnet restore "$SOLUTION"
           dotnet build "$SOLUTION" --configuration "$CONFIGURATION" --no-restore
           echo "duration-seconds=$(( $(date +%s) - start ))" >> "$GITHUB_OUTPUT"
   ```

2. Create the workflow `.github/workflows/use-composite.yml` that uses it.

   ```yaml
   name: Use the composite action

   on:
     pull_request:
       branches: [ ________ ]
     workflow_dispatch:

   permissions:
     contents: read

   jobs:
     build:
       runs-on: ubuntu-latest
       timeout-minutes: 15
       steps:
         - name: Check out the code
           uses: actions/checkout@v7

         - name: Build with the composite action
           id: build
           uses: ./.github/actions/________
           with:
             solution: Demoappaz204.sln

         - name: Show the duration
           run: echo "Restore and build took ${{ steps.build.outputs.duration-seconds }} seconds"
   ```

3. Push the branch and open a pull request. Open the run and look at the **Build with the composite action** step. Expand it. You should see the setup and the build steps **grouped inside one step**.
4. Check the **output**: the last step prints the duration.
5. **Break it on purpose**: remove `shell:` from the second step in the action and push. Read the error message. Put it back.
6. **Use it twice**: add a second job in the workflow that calls the same action with a different `dotnet-version`, for example `'9.0.x'`.

**Think about it**

- Why must `actions/checkout` come before the local action?
- Why can the action not read `secrets.NAME` directly, and how would you give it a token?
- When would a reusable workflow have been a better choice than a composite action?

**Stretch**

- Move the action into its own repository (`OWNER/dotnet-build-action`), tag `v1`, and use it as `OWNER/dotnet-build-action@v1`. What changes in the calling workflow? (No local checkout of the action is needed.)
- Use the composite action **inside** the reusable workflow from Lab A.

<details>
<summary>Check your work (a possible solution)</summary>

`.github/actions/dotnet-build/action.yml`:

```yaml
name: Build .NET solution
description: Set up .NET, restore and build a solution

inputs:
  solution:
    description: Path of the solution file
    required: true
  dotnet-version:
    description: SDK version to install
    required: false
    default: '8.0.x'
  configuration:
    description: Build configuration
    required: false
    default: Release

outputs:
  duration-seconds:
    description: How many seconds restore and build took
    value: ${{ steps.build.outputs.duration-seconds }}

runs:
  using: composite
  steps:
    - name: Set up .NET
      uses: actions/setup-dotnet@v5
      with:
        dotnet-version: ${{ inputs.dotnet-version }}

    - name: Restore and build
      id: build
      shell: bash
      env:
        SOLUTION: ${{ inputs.solution }}
        CONFIGURATION: ${{ inputs.configuration }}
      run: |
        start=$(date +%s)
        dotnet restore "$SOLUTION"
        dotnet build "$SOLUTION" --configuration "$CONFIGURATION" --no-restore
        echo "duration-seconds=$(( $(date +%s) - start ))" >> "$GITHUB_OUTPUT"
```

`.github/workflows/use-composite.yml`:

```yaml
name: Use the composite action

on:
  pull_request:
    branches: [ master ]
  workflow_dispatch:

permissions:
  contents: read

jobs:
  build:
    runs-on: ubuntu-latest
    timeout-minutes: 15
    steps:
      - name: Check out the code
        uses: actions/checkout@v7

      - name: Build with the composite action
        id: build
        uses: ./.github/actions/dotnet-build
        with:
          solution: Demoappaz204.sln

      - name: Show the duration
        run: echo "Restore and build took ${{ steps.build.outputs.duration-seconds }} seconds"
```

</details>

### Lab C: Publish an organisation starter workflow for new repositories

**Goal:** make the shared pipeline the easy default for every new repository.

**Before you start**

- You need an **organisation** (starter workflows are an organisation feature) and **write access** to its **public** `.github` repository. Your trainer or an organisation owner may have to create the repository.
- Remember: a public repository means **public content**. Use only generic content in the template, and keep the logic in the shared workflow from Lab A.

**Steps**

1. In the organisation, open (or create) a **public** repository named exactly **`.github`**.
2. Create the folder `workflow-templates` and these two files. Fill in the blanks.

   `workflow-templates/dotnet-ci.yml`

   ```yaml
   name: .NET CI (company standard)

   on:
     push:
       branches: [ ________ ]
     pull_request:
       branches: [ ________ ]

   permissions:
     contents: read

   jobs:
     build:
       uses: ________/shared-workflows/.github/workflows/dotnet-build.yml@v1
       with:
         solution: YourSolution.sln        # replace with the path of your solution
   ```

   `workflow-templates/dotnet-ci.properties.json`

   ```json
   {
     "name": ".NET CI (company standard)",
     "description": "Build and test a .NET solution using the company's shared, reviewed pipeline.",
     "iconName": "octicon check-circle",
     "categories": ["C#"],
     "filePatterns": ["\\.sln$"]
   }
   ```

   Use the `$default-branch` placeholder where the default branch should go.

3. Commit both files to the default branch of the `.github` repository.
4. **Test it.** Create a new repository in the organisation, add any file (or a solution file), and open **Actions → New workflow**. Look for a section with the organisation's name, and the starter workflow in it.
5. Choose **Configure**. Check that `$default-branch` has been replaced by the real branch name and that the file opens in the editor. Edit `solution`, commit it, and watch the run call the shared workflow.
6. Check that a repository with a `.sln` file in its root has the template suggested more prominently.

**Think about it**

- If you improve the starter workflow tomorrow, which repositories get the change? What about an improvement to the **shared** workflow?
- What information in the template would be a problem in a public repository?
- How could the organisation make sure that the shared pipeline actually runs, and is not simply deleted by a team? (Think of rulesets, required status checks and code owners.)

**If you cannot create an organisation**

A personal account cannot publish organisation starter workflows. Do the first four steps of this lab in a repository named `workflow-templates-demo`, and explain how the files would be placed. You can still test the **caller** workflow from the template as a normal workflow.

<details>
<summary>Check your work (a possible solution)</summary>

`workflow-templates/dotnet-ci.yml` (replace `YOUR-ORG`):

```yaml
name: .NET CI (company standard)

on:
  push:
    branches: [ $default-branch ]
  pull_request:
    branches: [ $default-branch ]

permissions:
  contents: read

jobs:
  build:
    uses: YOUR-ORG/shared-workflows/.github/workflows/dotnet-build.yml@v1
    with:
      solution: YourSolution.sln        # replace with the path of your solution
```

The `.properties.json` file is the one shown above. Both files must have the same base name (`dotnet-ci`). If the template does not appear, check that the repository is called exactly `.github`, is **public**, that the folder is named `workflow-templates`, that both files are on the default branch, and that you have permission to create workflows in the new repository.

</details>

---

## 8. Reference: glossary, cheat sheet, self-check

### Glossary

| Term | Meaning |
| --- | --- |
| **Reusable workflow** | A workflow that other workflows can call, declared with the `workflow_call` trigger |
| **Caller workflow** | The workflow that calls a reusable workflow |
| **Called workflow** | The reusable workflow that is being called |
| **`workflow_call`** | The trigger that makes a workflow reusable |
| **`secrets: inherit`** | A way for a caller to pass all of its secrets to a called workflow in the same organisation |
| **Composite action** | An action made of steps (shell commands and other actions) |
| **JavaScript action** | An action that runs a Node.js program |
| **Container action** | An action that runs in a Docker container (Linux runners) |
| **`action.yml`** | The metadata file that defines an action |
| **Starter workflow (workflow template)** | A template people can copy when creating a workflow |
| **`.github` repository** | A special organisation repository for starter workflows, profile and default community files |
| **`$default-branch`** | A placeholder in a starter workflow, replaced by the repository's default branch |
| **Semantic versioning** | MAJOR.MINOR.PATCH numbering that tells users how risky an update is |
| **Floating tag** | A tag such as `v1` that is moved to the newest release of that major version |
| **Pinning** | Referencing an exact version or commit SHA |
| **Allow-list** | A list of actions and reusable workflows that an organisation permits |
| **Configuration drift** | Copies of the same file slowly becoming different |
| **Inner source** | Letting many teams contribute to a shared internal project through pull requests |

### Cheat sheet

```yaml
# Reusable workflow (shared repository)
on:
  workflow_call:
    inputs:
      solution:
        type: string
        required: true
    secrets:
      NUGET_TOKEN:
        required: false
    outputs:
      version-label:
        value: ${{ jobs.build.outputs.version-label }}

# Caller
jobs:
  build:
    uses: OWNER/REPO/.github/workflows/dotnet-build.yml@v1
    with:
      solution: App.sln
    secrets:
      NUGET_TOKEN: ${{ secrets.NUGET_TOKEN }}

# Composite action: action.yml
runs:
  using: composite
  steps:
    - run: echo "hello"
      shell: bash

# Use a local action (after checkout)
steps:
  - uses: actions/checkout@v7
  - uses: ./.github/actions/my-action
```

| Need | Use |
| --- | --- |
| Share a whole pipeline | **Reusable workflow** |
| Share a few steps | **Composite action** |
| Logic needing code or the API | **JavaScript action** (`node24`) |
| A special tool environment | **Container action** |
| Give new repositories a standard start | **Starter workflow** in the `.github` repository |
| Let other repositories call a private workflow | Repository **Settings → Actions → General → Access** |
| Safe, repeatable consumption | `@v1.4.2` or a commit SHA |
| Receive updates through review | Dependabot for `github-actions` |
| Restrict what can run | Organisation **allow-list** of actions and reusable workflows |

### Self-check

Answer without looking, then check below.

1. What trigger makes a workflow reusable?
2. A caller job uses `uses:` to call a reusable workflow. Which keys can it **not** have?
3. In a reusable workflow, which repository's code does `actions/checkout` fetch by default, and why?
4. How does a reusable workflow return a value to its caller?
5. What is the difference between `secrets: inherit` and listing secrets explicitly?
6. Name two differences between a reusable workflow and a composite action.
7. What must every `run:` step in a composite action include?
8. Why must `actions/checkout` come before a local composite action?
9. Which type of action works only on Linux runners?
10. Where do starter workflows live, and why is that a concern for confidential content?
11. Does an improvement to a starter workflow reach repositories that already used it? Does an improvement to a reusable workflow reach its callers?
12. You rename an input of a shared workflow that callers use. What kind of release is that, and what should the version number be?
13. Name two ways to stop developers from adding unreviewed third-party actions.

**Answers**

1. `workflow_call`.
2. It cannot have `runs-on` or `steps`. The called workflow defines its own runners and steps.
3. The caller's. Inside a reusable workflow, the `github` context describes the caller's run, so checkout gets the caller's repository.
4. Through `outputs` under `workflow_call`, whose values point to job outputs of the called workflow. The caller reads them with `needs.JOB.outputs.NAME`.
5. `secrets: inherit` passes all of the caller's secrets (to a workflow in the same organisation or enterprise). Listing them passes only the named secrets, which follows least privilege.
6. For example: a reusable workflow reuses whole jobs with their own runners and can use secrets, environments and matrices, while a composite action reuses steps inside the caller's job on the same runner and cannot read `secrets` directly. Reusable workflow steps appear in the log individually, while a composite action appears as one step.
7. `shell:`, for example `shell: bash`.
8. The action's files are in the repository, and the runner starts with an empty workspace until checkout downloads them.
9. Container (Docker) actions.
10. In the `workflow-templates` folder of the organisation's `.github` repository, which must be **public**. Anything in the template is visible to everyone, so no confidential content may be placed there.
11. No for the starter workflow, because it is a copy made once. Yes for the reusable workflow, when the caller references a version that includes the change (a floating tag such as `@v1`, once it is moved).
12. A breaking change, so a new **major** version (for example `v2.0.0`). Callers on `@v1` keep working until they move.
13. For example: an organisation allow-list of permitted actions and reusable workflows, restricting actions to those created by the organisation (and verified creators), required reviews and code owners on `.github/workflows/`, and pinning to commit SHAs.

### Key takeaways

- Copies drift. **Write the pipeline once** and let repositories call it.
- A **reusable workflow** shares whole jobs (`workflow_call`, `inputs`, `secrets`, `outputs`). A **composite action** shares steps. Choose JavaScript or container actions only when you need more.
- Inside a reusable workflow, the `github` context and `actions/checkout` belong to the **caller**.
- **Starter workflows** are copies and live in a **public** `.github` repository. Keep them short and make them **call** a shared workflow.
- Treat shared workflows as a **product**: semantic versions, floating major tags, tests, code owners and protected tags.
- Control what may run with an **allow-list**, and keep consumers current with Dependabot.
- Node 20 is gone from GitHub Actions: JavaScript actions must use `node24`.
- One shared, reviewed pipeline gives operational excellence (consistent, reviewed, easy to fix) and lower cost (less duplicated effort, optimisation built in once).

### Where to read more

- Reusing workflow configurations (reusable workflows, composite actions, starter workflows): <https://docs.github.com/en/actions/reference/workflows-and-actions/reusing-workflow-configurations>
- Reuse workflows: <https://docs.github.com/en/actions/how-tos/reuse-automations/reuse-workflows>
- Creating workflow templates: <https://docs.github.com/en/actions/how-tos/reuse-automations/create-workflow-templates>
- Workflow syntax reference: <https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax>
- Node 20 removal notice: <https://github.blog/changelog/2026-09-23-node-20-is-no-longer-available-in-github-actions>
- GitHub Actions toolkit for JavaScript actions: <https://github.com/actions/toolkit>
- GitHub Well-Architected: <https://wellarchitected.github.com/>
