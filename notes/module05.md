# Continuous Integration: Build, Test and Package: Student Notes (Module 05)

These notes cover the theory from Module 05. Use them to revise after the session and as a companion to the three labs. In earlier modules you learned the parts of a workflow and how to control when it runs. In this module you put them to work on the most common job in software delivery: **proving that every change builds, passes its tests, and is safe to merge**.

GitHub Actions changes steadily. Action versions, runner images and limits move over time. Where something is likely to change, the notes say so, and the *Where to read more* section lists the official pages that stay current.

**What this module covers**

1. Build and test workflows for a .NET API and a React application
2. Marketplace actions for checkout and language setup
3. Dependency caching and build artifacts
4. Test results and status checks on pull requests, and required status checks with branch protection
5. GitHub Packages for build output, at a glance
6. Well-Architected Framework considerations: reliability through automated tests on every change, and performance efficiency through caching
7. Lab companion for the three labs

**Contents**

- [1. What continuous integration is](#1-what-continuous-integration-is)
- [2. Build and test workflows](#2-build-and-test-workflows)
- [3. Marketplace actions](#3-marketplace-actions)
- [4. Dependency caching and build artifacts](#4-dependency-caching-and-build-artifacts)
- [5. Test results, status checks and branch protection](#5-test-results-status-checks-and-branch-protection)
- [6. GitHub Packages at a glance](#6-github-packages-at-a-glance)
- [7. Well-Architected considerations](#7-well-architected-considerations)
- [8. Lab companion](#8-lab-companion)
- [9. Reference: glossary, cheat sheet, self-check](#9-reference-glossary-cheat-sheet-self-check)

---

## 1. What continuous integration is

**Continuous integration (CI)** is the practice of merging small changes into a shared branch often, and **automatically building and testing every change** so that problems are found within minutes of being introduced, not weeks later.

A CI workflow answers three questions for every change:

| Question | How the workflow answers it |
| --- | --- |
| **Does it build?** | Restore dependencies and compile the code |
| **Does it work?** | Run the automated tests |
| **Is it ready to ship?** | Package the output so that a later stage can deploy or publish it |

```mermaid
flowchart LR
    C[Pull request<br/>or push] --> CO[Check out<br/>the code]
    CO --> S[Set up<br/>the language]
    S --> R[Restore<br/>dependencies<br/>cache]
    R --> B[Build]
    B --> T[Test]
    T --> A[Upload results<br/>and artifacts]
    A --> G{All green?}
    G -- yes --> M[Merge allowed]
    G -- no --> X[Merge blocked]
```

### CI, delivery and deployment

| Term | Meaning |
| --- | --- |
| **Continuous integration** | Build and test every change automatically. This module. |
| **Continuous delivery** | Every change that passes CI is packaged and ready to release at the push of a button |
| **Continuous deployment** | Every change that passes is released automatically |

Modules 06 and 07 build on this module for deployment.

### Why it matters in regulated industries

For a bank or an insurer, CI is the **first control** in the change process. It gives you a repeatable, recorded proof that a specific commit was built and tested, by whom, and with what result. Combined with required status checks (section 5), it means that **no change can reach the main branch without passing the same checks**, and the record of that is kept.

---

## 2. Build and test workflows

### The shape of a CI workflow

Most CI workflows follow the same pattern.

```yaml
name: CI

on:
  pull_request:
    branches: [ main ]
  push:
    branches: [ main ]

permissions:
  contents: read

jobs:
  build-test:
    runs-on: ubuntu-latest
    timeout-minutes: 15
    steps:
      - uses: actions/checkout@v7          # 1. get the code
      - uses: actions/setup-dotnet@v5      # 2. install the language tools
        with:
          dotnet-version: '8.0.x'
      - run: dotnet build                  # 3. build
      - run: dotnet test                   # 4. test
```

- **`pull_request`** tests the proposed change *before* it is merged. This is the trigger that protects your main branch.
- **`push` to the main branch** tests what actually landed, and is a good moment to build the package for release.
- **`permissions: contents: read`** gives the automatic `GITHUB_TOKEN` only read access. A build does not need more.
- **`timeout-minutes`** stops a hung job (Module 04).

### Building and testing .NET

A typical .NET CI job runs these commands. They are the same commands a developer runs on their own computer, which is exactly the point: **the pipeline should do nothing that a person cannot reproduce locally.**

| Step | Command | Why |
| --- | --- | --- |
| Restore | `dotnet restore MySolution.sln` | Download the NuGet packages the projects need |
| Build | `dotnet build MySolution.sln --configuration Release --no-restore` | Compile. `--no-restore` avoids repeating the restore. |
| Test | `dotnet test MySolution.sln --configuration Release --no-build --verbosity normal` | Run unit tests. `--no-build` reuses the build output. |

Points to remember:

- **The exit code decides.** If any test fails, `dotnet test` exits with a non-zero code. GitHub marks the step as failed, and the job stops.
- **Choose the SDK explicitly.** `actions/setup-dotnet` installs the version you name. You can name it in the workflow (`dotnet-version: '8.0.x'`) or read it from a `global.json` file with `global-json-file`. Do not rely on whatever is installed on the runner.
- **Test projects** are ordinary projects (for example created with `dotnet new xunit`) that reference the project under test. `dotnet test` on the solution finds and runs all of them. If a solution has no test projects, `dotnet test` has nothing to run and the step passes without testing anything. A green build with **no tests** is a false comfort, so check that tests really ran.
- **Configuration.** Build in `Release` mode in CI, because that is what you ship.

### Building and testing React

A React application is built with Node.js and its package manager. The commands are defined in the project's `package.json`.

| Step | Command | Why |
| --- | --- | --- |
| Install | `npm ci` | Install **exactly** what `package-lock.json` says. Faster and stricter than `npm install`, and it fails if the lock file and `package.json` disagree. |
| Build | `npm run build` | Produce the production bundle |
| Test | `npm test` | Run the unit tests |

Points to remember:

- **Commit your lock file** (`package-lock.json`). Without it, builds are not repeatable and caching has nothing to key on.
- **Test runners can start in "watch" mode** and wait forever for input. In CI, run them in single-run mode. Many tools do this automatically when the environment variable `CI=true` is set (GitHub sets `CI=true` on every runner). Otherwise pass the tool's own flag, for example `--ci` or `--run`. The exact flag depends on your test framework.
- **Use the same Node.js version** as the team, set with `actions/setup-node`.
- The build and test scripts often live in a **sub-folder** such as `client/`. Set a working directory (below).

### One workflow, two jobs

A repository with a .NET API and a React front end can build both in **parallel** jobs, so the slower one does not delay the other.

```yaml
name: CI

on:
  pull_request:
    branches: [ main ]

permissions:
  contents: read

jobs:
  api:
    name: Build and test (API)
    runs-on: ubuntu-latest
    timeout-minutes: 15
    steps:
      - uses: actions/checkout@v7
      - uses: actions/setup-dotnet@v5
        with:
          dotnet-version: '8.0.x'
      - run: dotnet restore
      - run: dotnet build --configuration Release --no-restore
      - run: dotnet test --configuration Release --no-build

  web:
    name: Build and test (React)
    runs-on: ubuntu-latest
    timeout-minutes: 15
    defaults:
      run:
        working-directory: client      # all run: steps start in this folder
    steps:
      - uses: actions/checkout@v7
      - uses: actions/setup-node@v7
        with:
          node-version: '24'
      - run: npm ci
      - run: npm run build --if-present
      - run: npm test --if-present
        env:
          CI: 'true'
```

- `defaults.run.working-directory` sets the folder for every `run:` step in the job. It does not apply to `uses:` steps.
- `--if-present` makes npm skip a script that does not exist, instead of failing.
- The two jobs have **different names**. Section 5 explains why job names matter.

> **If your repository has only one of the two** (the course repository may be .NET only), build the part you have. The pattern for the other part is the same.

---

## 3. Marketplace actions

An **action** is a reusable step (Module 03). The **GitHub Marketplace** and public repositories hold thousands. For CI you need only a handful.

### The core set

| Action | What it does | Typical use |
| --- | --- | --- |
| `actions/checkout` | Downloads your repository's code onto the runner | The first step of almost every job |
| `actions/setup-dotnet` | Installs a .NET SDK version, and can cache NuGet packages | .NET builds |
| `actions/setup-node` | Installs Node.js, and can cache npm, Yarn or pnpm packages | React and other JavaScript builds |
| `actions/cache` | Saves and restores any folder between runs | Dependency caching |
| `actions/upload-artifact` | Saves files from a run | Test results, build output |
| `actions/download-artifact` | Retrieves files saved earlier in the same run | Passing build output between jobs |

All six are maintained by GitHub in the `actions` organization.

### Reading an action's page

Before you use an action, read its repository page.

- **Inputs** (`with:`) and **outputs**. Listed in the README and in its `action.yml` file.
- **Version tags.** Releases such as `v7`.
- **Who maintains it.** Actions from `actions/` (GitHub) or the vendor of the tool are the safest. A **verified creator** badge on the Marketplace means the publisher's identity was confirmed by GitHub.
- **Is it maintained?** Look for recent releases, open issues and how they are handled.
- **What does it do with your code and secrets?** It runs inside your job and can read what the job can read. Treat every third-party action as code that you run in your pipeline.

### Versions and trust

```yaml
- uses: actions/checkout@v7          # a major-version tag: moves when the author publishes v7.x
- uses: actions/checkout@v7.0.1      # an exact release tag
- uses: actions/checkout@a1b2c3d...  # a full commit SHA: cannot be changed after the fact
```

| Reference | Benefit | Risk |
| --- | --- | --- |
| Major tag (`@v7`) | Receives fixes and security updates automatically | The author can move the tag, so what runs can change without a commit from you |
| Full commit SHA | Immutable and fully repeatable | You must update it deliberately (Dependabot can do this, Module 08) |

A sensible policy for a regulated organization: **GitHub's own actions by major tag, third-party actions by full commit SHA after review**, and an allow-list of permitted actions set by an organization owner.

### Checking out code

`actions/checkout` has a few inputs worth knowing.

| Input | Meaning |
| --- | --- |
| `fetch-depth` | How much history to download. The default is `1` (only the latest commit), which is fast. Use `0` for full history, for example when a tool needs tags or the whole log. |
| `ref` | Which branch, tag or commit to check out, if not the one that triggered the run |
| `persist-credentials` | Whether the token stays in the local Git configuration. Setting it to `false` is a good habit when later steps do not push. |

For a pull request, checkout gets the **merge result** of the pull request, so the build tests what would land.

---

## 4. Dependency caching and build artifacts

These two features are often confused. They solve different problems.

| | **Cache** | **Artifact** |
| --- | --- | --- |
| **Purpose** | Make **future runs faster** by reusing files | **Keep or share files** produced by a run |
| **Typical content** | Downloaded dependencies (`~/.nuget/packages`, `~/.npm`) | Test reports, build output, logs, installers |
| **Who uses it** | Later runs of the workflow | People (download from the run page) and later jobs in the same run |
| **If missing** | The run is slower but still correct | Something that depends on it fails |
| **Actions** | `actions/cache`, or the `cache` option of `setup-*` actions | `actions/upload-artifact`, `actions/download-artifact` |

### Dependency caching

Every run starts on a **clean runner**. Without a cache, each run downloads the same packages again. A cache saves them at the end of a run and restores them at the start of the next.

```mermaid
flowchart TD
    S[Start of the job] --> K{Exact key<br/>found?}
    K -- yes --> H[Cache hit<br/>restore it]
    K -- no --> RK{A restore key<br/>matches?}
    RK -- yes --> P[Partial hit<br/>restore the closest older cache]
    RK -- no --> M[Cache miss<br/>start empty]
    H --> W[Run the build]
    P --> W
    M --> W
    W --> SV{Was it an exact hit?}
    SV -- no --> N[Save a new cache<br/>at the end of the job]
    SV -- yes --> D[Nothing to save]
```

**How `actions/cache` works**

```yaml
- name: Cache NuGet packages
  uses: actions/cache@v6
  with:
    path: ~/.nuget/packages
    key: nuget-${{ runner.os }}-${{ hashFiles('**/*.csproj') }}
    restore-keys: |
      nuget-${{ runner.os }}-
```

| Part | Meaning |
| --- | --- |
| `path` | The folder (or files) to save and restore |
| `key` | The exact name of this cache. If a cache with this exact key exists, it is restored (**cache hit**). |
| `hashFiles(...)` | A fingerprint of the files you name. When a dependency file changes, the key changes, so you get a fresh cache. |
| `restore-keys` | Fallback prefixes. If there is no exact match, the **most recent** cache with a matching prefix is restored (a **partial hit**), and a new cache is saved at the end. |
| `runner.os` | Keeps a Linux cache from being used on Windows, where paths and binaries differ |

**What to cache**

| Technology | Folder | Key built from |
| --- | --- | --- |
| .NET (NuGet) | `~/.nuget/packages` | `**/*.csproj`, or `**/packages.lock.json` if you use lock files |
| npm | `~/.npm` | `**/package-lock.json` |
| Yarn, pnpm | Their package stores | `yarn.lock`, `pnpm-lock.yaml` |

**The easy way: the `cache` option of the setup actions**

```yaml
- uses: actions/setup-node@v7
  with:
    node-version: '24'
    cache: npm                                  # also yarn or pnpm
    cache-dependency-path: client/package-lock.json
```

For npm, `setup-node` handles the folder, key and restore for you. It needs the lock file to exist.

`actions/setup-dotnet` has a `cache: true` option too, but it **requires a NuGet lock file** (`packages.lock.json`) and the step fails without one. To use it, enable lock files in your projects (`<RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>`), run `dotnet restore` once, and commit the generated `packages.lock.json` files. If you do not want lock files, use `actions/cache` as shown above.

**Rules to remember**

- **Caches are immutable.** A key, once saved, is not overwritten. To change a cache, change the key. That is why the key contains a hash of the dependency file.
- **Branch scope.** A run can restore caches created on its own branch and on its base branch (and the default branch), but not caches from unrelated branches. Pull requests benefit from the cache of the default branch, so keep the default branch warm.
- **Size and age.** Each repository gets 10 GB of cache storage at no extra cost, and administrators can raise the limit on a pay-as-you-go basis. When the limit is reached, the oldest entries are evicted. Caches that are not used for several days are also removed. Do not depend on a cache being there.
- **A cache is an optimisation, not a dependency.** The workflow must produce the same result whether the cache hits or misses.
- **Do not cache secrets** or anything sensitive. Caches can be read by workflows on the same branch scope.
- **Check that it works.** Run the workflow twice. The first run says the cache was not found and saves one. The second says it was restored, and the restore or install step should be faster. Open **Actions → Caches** (left sidebar) to see and delete entries.

### Build artifacts

An **artifact** is a file or folder that you save from a run, so that people or later jobs can use it.

```yaml
- name: Upload test results
  if: always()                          # even when tests failed
  uses: actions/upload-artifact@v7
  with:
    name: test-results
    path: TestResults/*.trx
    retention-days: 14
    if-no-files-found: warn
```

| Input | Meaning |
| --- | --- |
| `name` | The artifact's name. Must be **unique within the run**. |
| `path` | A file, folder or pattern to upload |
| `retention-days` | How long to keep it. The repository default is longer (typically 90 days) and can be shortened to save storage. |
| `if-no-files-found` | `warn` (default), `error` or `ignore` |

Artifacts appear in the **Artifacts** section at the bottom of the run summary page, where you can download them as a zip.

**Passing build output between jobs.** Each job has its own runner, so files do not carry over. Upload in one job and download in the next.

```yaml
jobs:
  build:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v7
      - uses: actions/setup-dotnet@v5
        with:
          dotnet-version: '8.0.x'
      - run: dotnet publish -c Release -o publish-output
      - uses: actions/upload-artifact@v7
        with:
          name: app-build
          path: publish-output

  verify:
    needs: build
    runs-on: ubuntu-latest
    steps:
      - uses: actions/download-artifact@v8
        with:
          name: app-build
          path: app
      - run: ls -R app
```

**Rules to remember**

- **Names must be unique per run.** In a matrix, include the matrix value in the name, for example `test-results-${{ matrix.os }}`, or the second upload fails.
- **Artifacts cannot be changed after upload** with the current versions of the actions. Upload a new one with a new name.
- **Use `if: always()`** on the upload step for test results and logs. The failing run is exactly when you need them.
- **Mind the content.** Artifacts can be downloaded by anyone with read access to the repository. Never upload secrets, `.env` files or configuration with credentials.
- **Storage counts** toward your plan, and artifacts expire after the retention period.
- **Artifacts are not releases.** Use artifacts for short-lived files from a run. For versioned packages that other people consume, use GitHub Packages or releases (section 6).

---

## 5. Test results, status checks and branch protection

### Seeing test results

There are several places where a person can see what happened.

| Where | What it shows |
| --- | --- |
| **The pull request, "Checks" section** | Each job as a **check** with a green tick, red cross or yellow dot. This is where reviewers look. |
| **The run page** | Jobs, annotations, artifacts, job summaries |
| **The job log** | The raw output of `dotnet test` or `npm test`, including the names of failing tests |
| **Annotations** | Errors and warnings raised by steps, shown on the run page |
| **Job summary** | Markdown a step writes to `$GITHUB_STEP_SUMMARY`, shown on the run page |
| **Artifacts** | A test report file (for example `.trx`) that you can download |

To make results easier to read, you can write a short summary from a step.

```yaml
- name: Summarise
  if: always()
  run: |
    echo "## Build summary" >> "$GITHUB_STEP_SUMMARY"
    echo "Commit: \`${{ github.sha }}\`" >> "$GITHUB_STEP_SUMMARY"
    echo "Result files:" >> "$GITHUB_STEP_SUMMARY"
    ls TestResults >> "$GITHUB_STEP_SUMMARY" || true
```

Marketplace actions can also read test result files and turn them into a **check** with per-test detail and annotations on the pull request. Examples exist for `.trx` and JUnit XML formats. These are third-party actions, so review them and pin them by commit SHA as described in section 3.

For .NET, you can write a results file with the logger option.

```text
dotnet test --logger "trx;LogFileName=test-results.trx" --results-directory TestResults
```

### Status checks

Every job in a workflow that runs on a pull request reports a **status check** to the pull request. The check's **name is the job's name**: the `name:` value if you set one, otherwise the job id.

```mermaid
flowchart LR
    PR[Pull request opened<br/>or updated] --> WF[Workflow runs]
    WF --> J1[Check: Build and test API]
    WF --> J2[Check: Build and test React]
    J1 --> RS{All required<br/>checks passed?}
    J2 --> RS
    RS -- yes --> OK[Merge button enabled]
    RS -- no --> NO[Merge button blocked]
```

Check results are:

| Result | Meaning |
| --- | --- |
| **Success** | The job passed |
| **Failure** | The job failed |
| **Pending / in progress** | Still running or waiting |
| **Skipped** | The job was skipped by an `if` condition. A skipped job counts as passing. |
| **Neutral / cancelled** | Not a pass or fail in the usual sense |

### Required status checks

By default, a failing check is only a warning: a person with the right permissions can still merge. A **required status check** turns it into a **gate**. The pull request cannot be merged until the check passes.

You can require checks in two places. Both achieve the same goal.

| | **Branch protection rule** (classic) | **Ruleset** (newer) |
| --- | --- | --- |
| Where | Settings → Branches | Settings → Rules → Rulesets |
| Strengths | Simple and widely known | Layered (several rulesets can apply), can be tested in **evaluate** mode before enforcing, a clear bypass list, can be set at **organization** level |
| Useful settings | Require a pull request, require status checks, require branches to be up to date, restrict who can push | The same rules, plus more, such as requiring code scanning results or restricting file paths |

**What to configure for CI**

1. **Require a pull request before merging.** No direct pushes to the protected branch.
2. **Require status checks to pass.** Add the check names (the job names) you want, for example `Build and test (API)`.
3. **Require branches to be up to date before merging** (optional). The pull request must contain the latest base branch before it can merge. Safer, but it means re-running checks after each merge by someone else.
4. **Optionally require approvals** (Module 01) and **conversation resolution**.
5. **Decide who can bypass.** Keep the bypass list minimal. Administrators often are on it by default, so check.

> **Plans.** Rulesets and protected branches are available in public repositories on GitHub Free, and in private repositories on paid plans (Pro, Team and Enterprise Cloud). Check your plan if you cannot see the options.

### Things that go wrong

| Problem | Cause and fix |
| --- | --- |
| The check name is **not in the list** when you add required checks | GitHub only offers checks that have **run successfully in the repository in the last seven days**. Run the workflow at least once first. For rulesets above repository level, you must type the exact name. |
| The pull request says **"Expected: Waiting for status to be reported"** forever | The workflow did not run, often because of a **path or branch filter**. A skipped *workflow* never reports a check. Do not path-filter a workflow that provides a required check, or add an always-running job with the same name. |
| Renaming a job breaks the gate | The required name no longer exists. Update the ruleset. Treat job names as part of an interface. |
| **A matrix** creates names like `build (8.0.x)` | Required checks match on **job name**, not on the workflow or the matrix. Name matrix jobs predictably, and require each name you care about, or add one final "all checks" job that depends on the matrix and require that. |
| A job is skipped by `if` and the pull request is mergeable | A skipped job counts as passing. Be careful with conditions on required jobs. |
| The workflow does not run for a **merge queue** | A merge queue needs the workflow to include the `merge_group` event in `on:`. |
| **Forks** | Pull requests from forks run with limited permissions and may need approval before they run |
| Checks must pass on the **latest commit** | Results from earlier commits do not count. Pushing a new commit starts the checks again. |

> **A required check is only as strong as the workflow behind it.** Anyone who can change the workflow file in a pull request could weaken the check in that same pull request. Protect `.github/workflows/` with code owners and required reviews, and consider organization-level rulesets and required workflows for important checks.

---

## 6. GitHub Packages at a glance

**GitHub Packages** is a package hosting service built into GitHub. It stores the **versioned output** of your build, such as a library or container image, next to your code, and controls access with the same permissions and the same `GITHUB_TOKEN`.

### What it hosts

| Registry | Package type | Address (pattern) |
| --- | --- | --- |
| **Container registry** | Docker and OCI images | `ghcr.io/OWNER/IMAGE` |
| **NuGet** | .NET libraries | `https://nuget.pkg.github.com/OWNER/index.json` |
| **npm** | JavaScript packages | `https://npm.pkg.github.com` |
| **Maven and Gradle** | Java libraries | `https://maven.pkg.github.com/OWNER/REPOSITORY` |
| **RubyGems** | Ruby libraries | `https://rubygems.pkg.github.com/OWNER` |

`OWNER` is the user or organization account name.

### Why use it

- **One place for code and packages.** Packages are linked to the repository, with its permissions.
- **Authentication with the workflow token.** A workflow can publish with `GITHUB_TOKEN`, so you do not need to store a separate credential.
- **Private by default for private repositories**, and access can follow repository access.
- **Traceability.** A package version links back to the commit and workflow run that built it.

### Publishing from a workflow

The token needs permission to write packages. Set it with `permissions`.

```yaml
name: Publish package

on:
  push:
    tags: [ 'v*' ]                  # publish only when a version tag is pushed

permissions:
  contents: read
  packages: write                   # needed to publish

jobs:
  publish:
    runs-on: ubuntu-latest
    timeout-minutes: 15
    steps:
      - uses: actions/checkout@v7

      - uses: actions/setup-dotnet@v5
        with:
          dotnet-version: '8.0.x'
          source-url: https://nuget.pkg.github.com/${{ github.repository_owner }}/index.json
        env:
          NUGET_AUTH_TOKEN: ${{ secrets.GITHUB_TOKEN }}

      - name: Pack
        run: dotnet pack --configuration Release --output nupkg -p:PackageVersion="${GITHUB_REF_NAME#v}"

      - name: Push
        run: dotnet nuget push "nupkg/*.nupkg" --api-key "${{ secrets.GITHUB_TOKEN }}" --skip-duplicate
```

Points to remember:

- **Publish on a tag or on the main branch, not on every pull request.** Packages are for versions that people consume. A pull request build belongs in an artifact.
- **Versions.** Use a clear scheme (such as semantic versioning). Package registries generally do not accept the same version twice with different content.
- **`packages: write`** is the key permission. Use the minimum permissions needed, and give them only to the workflow or job that publishes.
- **Consuming a package** needs authentication for private packages. Developers use a personal access token with the right scope. Workflows use `GITHUB_TOKEN` (and the repository must have access to the package).
- **Storage and transfer** are covered by plan allowances. Check the current billing page.

### Artifact, package or release?

| Need | Use |
| --- | --- |
| Test report or logs from one run, for people to download | **Artifact** |
| Build output passed from the build job to the deploy job in the same run | **Artifact** |
| A versioned library or image that other projects and teams install | **Package** |
| A named version of the product with notes and downloadable files, for end users | **Release** |

---

## 7. Well-Architected considerations

This module's two pillars from the outline are **reliability** and **performance efficiency**. They come from the cloud providers' well-architected frameworks. GitHub's own Well-Architected Framework has five pillars: Productivity, Collaboration, Application Security, Governance and Architecture. Reliability sits mainly in *Architecture* and *Governance*, and speed in *Productivity*. The ideas are the same.

### Reliability: automated tests on every change

| Principle | How it shows up in CI |
| --- | --- |
| **Test every change before it merges** | The `pull_request` trigger runs the build and tests on each proposed change. |
| **Make the gate unavoidable** | Required status checks and a protected branch mean a failing change cannot merge, even by mistake. |
| **Catch problems early, where they are cheap** | A failing test on a pull request costs minutes. The same defect in production costs far more. |
| **Fast, reliable tests** | Tests that fail at random ("flaky" tests) teach people to ignore failures. Fix or quarantine them. |
| **Repeatable builds** | Pinned SDK and Node versions, lock files, `npm ci`, and a clean runner every time. |
| **Test what you ship** | Build in `Release` mode and test the same output you package. |
| **Keep evidence** | Test result artifacts and run history show what was tested for each commit. |
| **Fail loudly** | Do not use `continue-on-error` to hide failing tests. A green build must mean something. |
| **Cover the gaps** | Measure test coverage trends, and watch for a "green" build that ran zero tests. |

### Performance efficiency: caching and focused work

| Principle | How it shows up in CI |
| --- | --- |
| **Cache dependencies** | `actions/cache` or the `cache` option avoids downloading the same packages on every run. |
| **Restore, do not rebuild** | Build once, upload the output as an artifact, and let later jobs download it instead of rebuilding. |
| **Parallel jobs** | The API and the React application build at the same time. |
| **`--no-restore`, `--no-build`** | Do not repeat work that an earlier step already did. |
| **Shallow checkout** | `fetch-depth: 1` (the default) downloads only what the build needs. |
| **Cancel superseded runs** | A concurrency group cancels runs for commits that have been replaced (Module 04). |
| **Measure** | Compare durations of the same job with and without the cache, and watch the slowest steps in the logs. |

### Balance the two

Caching makes the pipeline faster, but a cache is an **optimisation, not a source of truth**. A reliable pipeline gives the same result when the cache is empty. If a stale cache ever produces a strange result, deleting the cache entry must fix it. Reliability comes first, speed second.

---

## 8. Lab companion

Your trainer will say which repository you use. The examples assume the course's .NET sample repository: solution `Demoappaz204.sln`, application code in the `Demoappaz204/` folder, and default branch `master`. If your repository also contains a React application, use the React job from section 2. Adapt names to your repository.

Work on a **branch** and use **pull requests**, because the whole module is about pull request checks.

### Lab A: Build and test the sample .NET API and React application on every pull request

**Goal:** a workflow that builds and tests on every pull request, and shows a check on each.

**Before you start: make sure there is something to test**

1. Check for a test project (a project whose name contains `Tests`, or a folder with `[Fact]` or `[Test]` methods).
2. If your repository has **no tests**, ask your trainer for the starter test project, or create a small one with these commands on your branch and commit the result. (Run them in the folder with the `.sln` file.)

   ```text
   dotnet new xunit -o Demoappaz204.Tests
   dotnet add Demoappaz204.Tests reference Demoappaz204/Demoappaz204.csproj
   dotnet sln add Demoappaz204.Tests/Demoappaz204.Tests.csproj
   dotnet test
   ```

   Run `dotnet test` on your own machine first. The pipeline should do nothing that you cannot reproduce locally.

**Steps**

3. Create a branch, for example `lab-ci`.
4. Create `.github/workflows/ci.yml`. Complete the skeleton.

   ```yaml
   name: CI

   on:
     pull_request:
       branches: [ ________ ]       # the default branch of your repository
     workflow_dispatch:

   permissions:
     contents: ________              # the least access that a build needs

   jobs:
     api:
       name: Build and test (API)
       runs-on: ubuntu-latest
       timeout-minutes: 15
       steps:
         - name: Check out the code
           uses: actions/checkout@v7

         - name: Set up .NET
           uses: actions/setup-dotnet@v5
           with:
             dotnet-version: '________'

         - name: Restore
           run: dotnet restore ________.sln

         - name: Build
           run: dotnet build ________.sln --configuration Release --no-restore

         - name: Test
           run: dotnet test ________.sln --configuration Release --no-build --verbosity normal
   ```

5. If your repository has a React application, add a second job from the pattern in section 2 (adjust the `working-directory`). Give it a **different job name**.
6. Commit, push the branch and **open a pull request** to the default branch.
7. On the pull request, scroll to the **Checks** section and watch the job run.
8. Open the run. Find in the log: the SDK version, the number of tests found and passed.

**Check yourself**

- What tells you that tests really ran, rather than "no tests found"?
- Why `--no-restore` and `--no-build`?
- Why does the workflow not give `GITHUB_TOKEN` write access?

<details>
<summary>Check your work (a possible solution)</summary>

```yaml
name: CI

on:
  pull_request:
    branches: [ master ]
  workflow_dispatch:

permissions:
  contents: read

jobs:
  api:
    name: Build and test (API)
    runs-on: ubuntu-latest
    timeout-minutes: 15
    steps:
      - name: Check out the code
        uses: actions/checkout@v7

      - name: Set up .NET
        uses: actions/setup-dotnet@v5
        with:
          dotnet-version: '8.0.x'

      - name: Restore
        run: dotnet restore Demoappaz204.sln

      - name: Build
        run: dotnet build Demoappaz204.sln --configuration Release --no-restore

      - name: Test
        run: dotnet test Demoappaz204.sln --configuration Release --no-build --verbosity normal
```

The test project steps in this lab were written from the repository's structure and were not run for every setup. If a step fails, read the error in the log and compare it with your local run.

</details>

### Lab B: Add dependency caching and upload test results as artifacts

**Goal:** make the second run faster, and keep the test results.

**Steps**

1. On the same branch, edit `ci.yml`.
2. **Add a cache step** after *Set up .NET* and before *Restore*.

   ```yaml
         - name: Cache NuGet packages
           uses: actions/cache@v6
           with:
             path: ~/.nuget/packages
             key: nuget-${{ runner.os }}-${{ hashFiles('**/*.csproj') }}
             restore-keys: |
               nuget-${{ runner.os }}-
   ```

3. **Change the test step** to write a results file, and add an upload step after it.

   ```yaml
         - name: Test
           run: dotnet test ________.sln --configuration Release --no-build --logger "trx;LogFileName=test-results.trx" --results-directory TestResults

         - name: Upload test results
           if: always()
           uses: actions/upload-artifact@v7
           with:
             name: ________
             path: TestResults/*.trx
             retention-days: 14
             if-no-files-found: warn
   ```

4. Commit and push. This is **run 1**. Open **Actions → Caches** afterwards. A cache should now exist.
5. Make a trivial change (for example add a comment to the workflow), commit and push. This is **run 2**.
6. Compare the two runs.

   | Question | Run 1 | Run 2 |
   | --- | --- | --- |
   | What does the cache step say (hit or miss)? | | |
   | How long did *Restore* take? | | |
   | Total run time | | |
   | Is there a post-step "Save cache"? What did it say? | | |

7. Open the run summary page. In **Artifacts**, download the test results file and open it. Find the name of at least one test.
8. **Break a test on purpose** in a new commit (change an expected value). Push. Check that the run fails **and** the artifact is still uploaded. That is what `if: always()` is for.
9. Fix the test again.

**If your repository has a React application**, use the built-in cache of `setup-node`:

```yaml
      - uses: actions/setup-node@v7
        with:
          node-version: '24'
          cache: npm
          cache-dependency-path: client/package-lock.json
```

**Experiments**

- Change a package version in a `.csproj` file. The key changes. What does the cache step report now? (Partial hit through `restore-keys`, then a new cache is saved.)
- Delete the cache entry in **Actions → Caches** and run again. Does the workflow still pass? (It must.)
- Add `retention-days: 1` and note when the artifact will expire.

<details>
<summary>Check your work (a possible solution)</summary>

```yaml
name: CI

on:
  pull_request:
    branches: [ master ]
  workflow_dispatch:

permissions:
  contents: read

jobs:
  api:
    name: Build and test (API)
    runs-on: ubuntu-latest
    timeout-minutes: 15
    steps:
      - name: Check out the code
        uses: actions/checkout@v7

      - name: Set up .NET
        uses: actions/setup-dotnet@v5
        with:
          dotnet-version: '8.0.x'

      - name: Cache NuGet packages
        uses: actions/cache@v6
        with:
          path: ~/.nuget/packages
          key: nuget-${{ runner.os }}-${{ hashFiles('**/*.csproj') }}
          restore-keys: |
            nuget-${{ runner.os }}-

      - name: Restore
        run: dotnet restore Demoappaz204.sln

      - name: Build
        run: dotnet build Demoappaz204.sln --configuration Release --no-restore

      - name: Test
        run: dotnet test Demoappaz204.sln --configuration Release --no-build --logger "trx;LogFileName=test-results.trx" --results-directory TestResults

      - name: Upload test results
        if: always()
        uses: actions/upload-artifact@v7
        with:
          name: test-results
          path: TestResults/*.trx
          retention-days: 14
          if-no-files-found: warn
```

A small application may restore its packages in seconds, so the saving can be modest. The effect grows with the number and size of dependencies.

</details>

### Lab C: Make the workflow a required status check on the main branch and test a blocked merge

**Goal:** turn the check into a gate, then prove that a failing pull request cannot merge.

**Prerequisites**

- The workflow from Labs A and B has run on a pull request **in the last seven days**, and the workflow file is on the default branch. (Merge the CI workflow first, from a pull request, while no gate exists yet.)
- You have **admin** access to the repository, and your plan supports rulesets or protected branches (public repositories on Free, or a paid plan for private ones).

**Part 1: Create the rule** (use a ruleset, or the classic branch protection rule if your trainer prefers)

*Ruleset*

1. Open the repository's **Settings → Rules → Rulesets → New ruleset → New branch ruleset**.
2. Name it, for example `protect-default-branch`.
3. Set **Enforcement status** to **Active**. (Use *Evaluate* first if you want to see its effect without blocking anyone.)
4. Under **Target branches**, add the **default branch**.
5. Enable **Require a pull request before merging**.
6. Enable **Require status checks to pass**, choose **Add checks**, and select **Build and test (API)**. If the name does not appear, check that the workflow has run on a pull request in the last seven days.
7. Optionally enable **Require branches to be up to date before merging**.
8. Review the **Bypass list**. Remove anyone who should not be able to skip the rule.
9. **Create** the ruleset.

*Classic branch protection*

1. **Settings → Branches → Add branch protection rule**, branch name pattern = your default branch.
2. Tick **Require a pull request before merging** and **Require status checks to pass before merging**, then search for and add `Build and test (API)`.
3. Decide whether to tick **Do not allow bypassing the above settings**. Without it, administrators can bypass.
4. **Create**.

> The setting names move around in the web interface from time to time. If something is not where these notes say, look for the same words nearby.

**Part 2: Test that a failing change is blocked**

10. Create a new branch, `lab-blocked`.
11. Break a test on purpose: change an expected value so that the test fails.
12. Push and open a pull request to the default branch.
13. Wait for the **Build and test (API)** check to fail. Record what you see.

    | Question | What you observed |
    | --- | --- |
    | Is the check red? | |
    | What does the merge box say? | |
    | Is the **Merge** button available? | |
    | Can you see which test failed? Where? | |

14. Try to push the same change **directly** to the default branch from your computer. What error appears? (You should see a message that the branch is protected, or that changes must be made through a pull request.)

**Part 3: Fix it and merge**

15. Fix the test and push to the same branch. A new run starts.
16. When the check turns green, confirm that the merge box now allows the merge. Merge the pull request.

**Part 4: Try the traps (optional)**

- Rename the job in the workflow, push, and look at the pull request. The old required name now never reports. What does the merge box say? Rename it back.
- Add a path filter to the workflow so that it skips for documentation changes. Open a pull request that changes only `README.md`. What happens to the required check? What does that tell you about filters on required workflows?
- Ask someone to test whether they can bypass the rule. Should they be able to?

**Check yourself**

- Why must the check have run recently before you can require it?
- Why does the required check use the **job name**?
- Why is the ruleset only as trustworthy as the people who can change `.github/workflows/`?

---

## 9. Reference: glossary, cheat sheet, self-check

### Glossary

| Term | Meaning |
| --- | --- |
| **Continuous integration (CI)** | Building and testing every change automatically |
| **Build** | Compiling code and producing runnable output |
| **Unit test** | A small automated check of one piece of code |
| **`dotnet restore`** | Downloads NuGet dependencies for a .NET project |
| **`npm ci`** | Installs exactly the dependencies in `package-lock.json` |
| **Lock file** | A file recording exact dependency versions, for repeatable builds |
| **Marketplace** | The catalogue of shared actions |
| **Verified creator** | A Marketplace publisher whose identity GitHub has verified |
| **Cache** | Files saved between runs to make them faster |
| **Cache key** | The exact name of a cache |
| **Restore key** | A fallback prefix used when the exact key is not found |
| **Cache hit / miss** | The cache was found, or not found |
| **Artifact** | Files saved from a run, for people or later jobs |
| **Retention** | How long an artifact is kept |
| **Status check** | A pass or fail result reported to a commit or pull request |
| **Required status check** | A check that must pass before the pull request can merge |
| **Branch protection rule** | A classic setting that restricts a branch |
| **Ruleset** | A newer, layered way to define rules for branches and tags |
| **Bypass list** | People or roles who may skip a rule |
| **Merge queue** | A feature that tests pull requests in order before merging them |
| **GitHub Packages** | GitHub's package hosting for containers, NuGet, npm, Maven and more |
| **`GITHUB_TOKEN`** | The automatic, short-lived token for a workflow run |
| **Flaky test** | A test that sometimes passes and sometimes fails without a code change |

### Cheat sheet

```yaml
name: CI
on:
  pull_request:
    branches: [ main ]
permissions:
  contents: read
jobs:
  build-test:
    name: Build and test        # this is the status check name
    runs-on: ubuntu-latest
    timeout-minutes: 15
    steps:
      - uses: actions/checkout@v7
      - uses: actions/setup-dotnet@v5
        with:
          dotnet-version: '8.0.x'
      - uses: actions/cache@v6
        with:
          path: ~/.nuget/packages
          key: nuget-${{ runner.os }}-${{ hashFiles('**/*.csproj') }}
          restore-keys: nuget-${{ runner.os }}-
      - run: dotnet restore
      - run: dotnet build --configuration Release --no-restore
      - run: dotnet test --configuration Release --no-build --logger "trx" --results-directory TestResults
      - if: always()
        uses: actions/upload-artifact@v7
        with:
          name: test-results
          path: TestResults
```

| Need | Use |
| --- | --- |
| Get the code | `actions/checkout` |
| Install .NET or Node | `actions/setup-dotnet`, `actions/setup-node` |
| Exact dependencies in Node | `npm ci` |
| Reuse downloaded packages | `actions/cache`, or `cache:` in `setup-node` |
| Keep test results | `actions/upload-artifact` with `if: always()` |
| Pass build output to another job | `upload-artifact` then `download-artifact` |
| Block a failing merge | Required status check in a ruleset or branch protection |
| Publish a versioned package | GitHub Packages, with `permissions: packages: write` |
| Run a command in a sub-folder | `defaults.run.working-directory` |

### Self-check

Answer without looking, then check below.

1. What question does each of the three stages (build, test, package) answer?
2. Why does `npm ci` suit CI better than `npm install`?
3. What is the difference between a cache and an artifact?
4. In `actions/cache`, what do `key` and `restore-keys` do, and why does the key include `hashFiles(...)`?
5. Why must a workflow still pass when the cache is empty?
6. Why use `if: always()` on the step that uploads test results?
7. What is the name of a status check, and what happens if you rename the job?
8. Why might a pull request wait forever for a required check, even though nothing failed?
9. A required job is skipped by an `if` condition. Does the pull request block?
10. When can you add a check to the required list?
11. Which permission does a workflow need to publish to GitHub Packages?
12. When should a workflow publish a package: on every pull request, or on a version tag? Why?

**Answers**

1. Build: does it compile? Test: does it behave correctly? Package: is the output ready to deliver?
2. It installs exactly what the lock file says, so builds are repeatable, and it fails if the lock file and `package.json` disagree. It is also faster, because it does not resolve versions.
3. A cache makes later runs faster by reusing files such as dependencies, and the workflow still works without it. An artifact keeps or shares files produced by a run, such as test results or build output, and something may depend on it.
4. `key` is the exact name of the cache. `restore-keys` are fallback prefixes used on a miss, restoring the closest older cache. The hash of the dependency files makes the key change when dependencies change, so a fresh cache is saved.
5. A cache is an optimisation. It can be evicted, expire or be missing on a new branch, so the result must not depend on it.
6. Without it, a failing test step stops the job and the upload is skipped, and that is exactly when you need the results.
7. It is the job's name (`name:` if set, otherwise the job id). If you rename the job, the old required name never reports, and the pull request waits.
8. The workflow did not run, for example because of a path or branch filter, so the required check was never reported.
9. No. A job skipped by a condition counts as passing.
10. After it has run successfully in the repository within the last seven days.
11. `packages: write` (together with `contents: read` for checkout).
12. On a version tag (or a release from the main branch), because packages are versions that others consume. Pull request builds belong in artifacts.

### Key takeaways

- CI means every change is built and tested automatically, before it merges.
- Pipelines should run the same commands a developer runs locally, with pinned tool versions and lock files.
- Use a few trusted actions. Pin third-party actions by commit SHA.
- **Caches** speed up future runs and are optional. **Artifacts** keep results and build output.
- Upload test results with `if: always()`.
- A **required status check** turns a green tick into a gate. The check name is the **job name**, and it must have run recently to be selectable.
- Path filters on a required workflow can block pull requests forever.
- GitHub Packages holds versioned build output. Publish on tags or the main branch, with `packages: write`.
- Reliability first, speed second: the pipeline must give the same answer with or without a cache.

### Where to read more

- Building and testing .NET: <https://docs.github.com/en/actions/tutorials/build-and-test-code/dotnet>
- Building and testing Node.js: <https://docs.github.com/en/actions/tutorials/build-and-test-code/nodejs>
- Dependency caching reference: <https://docs.github.com/en/actions/reference/workflows-and-actions/dependency-caching>
- Storing and sharing data from a workflow (artifacts): <https://docs.github.com/en/actions/tutorials/store-and-share-data>
- Troubleshooting required status checks: <https://docs.github.com/en/pull-requests/how-tos/merge-and-close-pull-requests/troubleshooting-required-status-checks>
- Rulesets: <https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/about-rulesets>
- GitHub Packages: <https://docs.github.com/en/packages>
- Actions on GitHub: <https://github.com/actions>
- GitHub Well-Architected: <https://wellarchitected.github.com/>
