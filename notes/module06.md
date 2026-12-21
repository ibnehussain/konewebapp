# Secrets, Environments and Continuous Deployment: Student Notes (Module 06)

These notes cover the theory from Module 06. Use them to revise after the session and as a companion to the deployment lab. In Module 05 you proved that every change builds and passes its tests. In this module you take a tested build and **deliver it to a running environment** safely: without leaking credentials, with the right people approving, and with a way back when something goes wrong.

Cloud services and GitHub features change often. Console screens, setting names, IAM policy details and plan limits move over time. Where something is likely to change, the notes say so, and the *Where to read more* section lists the official pages that stay current.

**What this module covers**

1. Secrets and variables at repository, environment and organisation level
2. Environments with required reviewers, wait timers and deployment branch rules
3. Deployment workflows, approvals and the deployments view
4. Release and rollback approach
5. Lab companion: deploy the sample API to AWS Elastic Beanstalk from a workflow

**Contents**

- [1. Secrets and variables](#1-secrets-and-variables)
- [2. Environments and protection rules](#2-environments-and-protection-rules)
- [3. Authenticating to the cloud without stored keys (OIDC)](#3-authenticating-to-the-cloud-without-stored-keys-oidc)
- [4. Deployment workflows, approvals and the deployments view](#4-deployment-workflows-approvals-and-the-deployments-view)
- [5. Release and rollback approach](#5-release-and-rollback-approach)
- [6. Controls summary for regulated environments](#6-controls-summary-for-regulated-environments)
- [7. Lab companion](#7-lab-companion)
- [8. Reference: glossary, cheat sheet, self-check](#8-reference-glossary-cheat-sheet-self-check)

---

## 1. Secrets and variables

A deployment needs information that should not be in your code: a cloud role or account, a region, an application name, an API key. GitHub gives you two places to keep it.

| | **Secret** | **Variable** (configuration variable) |
| --- | --- | --- |
| **Holds** | Sensitive values: keys, tokens, passwords, certificates | Non-sensitive settings: region, application name, URLs, feature switches |
| **Stored** | Encrypted. Once saved, you **cannot read it back** in the interface. You can only replace it. | Plain text. Visible and editable. |
| **Read in a workflow** | `${{ secrets.NAME }}` | `${{ vars.NAME }}` |
| **In logs** | **Masked** (shown as `***`) if the exact value is printed | Shown as is |
| **Use for** | Anything that would cause harm if it leaked | Anything you want to change without editing the workflow file |

> **Rule of thumb:** if you would be uncomfortable seeing the value on a projector, it is a secret.

Both are different from the `env:` block in a workflow file. Anything written in a workflow file is committed to the repository, visible to everyone who can read it, and kept in history forever.

### Three levels

Secrets and variables can be defined at three levels.

```mermaid
flowchart TD
    O[Organisation level<br/>shared by selected repositories] --> R[Repository level<br/>all workflows in one repository]
    R --> E[Environment level<br/>only jobs that use that environment]
    E --> J[A job reads secrets.NAME]
    O -. lowest priority .-> J
    E -. highest priority .-> J
```

| Level | Where to set it | Available to | Typical use |
| --- | --- | --- | --- |
| **Organisation** | Organisation **Settings → Secrets and variables → Actions** | Repositories you choose: all, only private, or a selected list | A shared registry token, or a company-wide setting, managed centrally |
| **Repository** | Repository **Settings → Secrets and variables → Actions** | All workflows in the repository | A value used by CI and every environment |
| **Environment** | Repository **Settings → Environments → (name)** | Only jobs that declare that environment, and only after its protection rules pass | Production credentials, the production URL, a different region for each stage |

**Precedence.** If the same name exists at several levels, the **most specific one wins**: environment, then repository, then organisation.

This is how one workflow deploys to different targets. The workflow says `${{ vars.EB_ENVIRONMENT }}`. In the *staging* environment that variable holds the staging name. In the *production* environment it holds the production name. The workflow does not change.

### Limits and rules

- Names may contain only letters, digits and underscores, cannot start with a digit, cannot start with `GITHUB_`, and are case-insensitive.
- A secret can be up to **48 KB**.
- You can store up to 1,000 organisation secrets, 100 repository secrets and 100 environment secrets.
- Repository and organisation secrets are read when the run is queued. **Environment secrets are read only when a job that uses the environment starts**, which is after approvals.
- Creating and changing secrets needs admin access to the repository.

### Creating them

In the interface: **Settings → Secrets and variables → Actions**, then the **Secrets** or **Variables** tab, then **New repository secret** (or variable). For an environment, open **Settings → Environments**, choose the environment and add them there.

On the command line, with the GitHub CLI:

```text
gh secret set AWS_ROLE_ARN --env staging --body "arn:aws:iam::123456789012:role/example"
gh variable set AWS_REGION --env staging --body "ap-south-1"
gh secret list --env staging
```

(These values are examples. The ARN above is a placeholder, not a real role.)

### Using them

```yaml
steps:
  - name: Show the target (a variable is fine to print)
    run: echo "Deploying to ${{ vars.EB_ENVIRONMENT }}"

  - name: Call a service
    env:
      API_KEY: ${{ secrets.API_KEY }}     # pass secrets through env, one step at a time
    run: ./call-service.sh
```

**Good habits**

- **Pass a secret only to the step that needs it**, through `env:` (or an action input). Do not put secrets at workflow level where every step can read them.
- **Never `echo` a secret**, and never enable shell tracing (`set -x`) in a step that handles one.
- **Do not build secrets from other values**, such as base64 or URL-encoded versions. GitHub masks the exact value you stored, and a transformed copy is not recognised, so it can appear in the log in readable form.
- **Avoid structured secrets.** A secret that is a block of JSON or YAML masks poorly. Store each field as its own secret.
- **Do not use `secrets` in an `if:`** on a job. The context is not available there. Copy the check into an environment variable or step output instead.
- **Fork pull requests do not receive secrets**, except the read-only `GITHUB_TOKEN`. This is by design: a stranger's pull request must not be able to read your keys.
- **Dependabot has its own secret store.** Workflows triggered by Dependabot cannot see Actions secrets (Module 08).
- **Treat a leaked secret as compromised.** If a secret ever appears in code, a log or a chat, **rotate it first** (create a new one and revoke the old one), then clean up. Deleting the file or rewriting history does not un-leak it. Secret scanning and push protection (Module 01) help prevent this.

### The best secret is no secret

Long-lived keys are risky: they can be copied, forgotten and never rotated. Where the cloud provider supports it, use **OpenID Connect (OIDC)** so that the workflow gets a short-lived credential for the duration of one job and no key is stored at all. Section 3 explains how. The lab uses it.

---

## 2. Environments and protection rules

An **environment** is a named deployment target in a repository, such as `dev`, `staging` or `production`. It is where you attach **rules** and **secrets** that belong to that target.

A job opts in with one line:

```yaml
jobs:
  deploy:
    runs-on: ubuntu-latest
    environment: production
```

From that moment, the job **must satisfy the environment's protection rules before it starts**, and only then can it read the environment's secrets and variables.

### Protection rules

| Rule | What it does |
| --- | --- |
| **Required reviewers** | Up to **six** people or teams must approve the job. **One** approval from the list is enough. |
| **Prevent self-review** | The person who started the deployment cannot approve it, even if listed as a reviewer. This gives you a second pair of eyes (**separation of duties**). |
| **Wait timer** | The job waits for a number of minutes (1 to 43,200, which is 30 days) before it proceeds. Waiting time is not billed. Useful as a cooling-off period or to give time to cancel. |
| **Deployment branches and tags** | Restrict which branches or tags may deploy: no restriction, **protected branches only**, or **selected branches and tags** by name pattern. For example, only `master` and `release/*` may deploy to production. |
| **Custom deployment protection rules** | GitHub Apps can add automated gates, for example a check against a change-management or monitoring system. Up to six can be enabled on an environment. |
| **Allow administrators to bypass** | By default, administrators can bypass the rules. You can turn this off for stricter control. |

### How an approval works

```mermaid
sequenceDiagram
    participant D as Developer
    participant W as Workflow run
    participant R as Required reviewer
    participant E as Production environment
    D->>W: Push to master
    W->>W: Build and test, deploy to staging
    W->>E: Job for production starts
    E-->>W: Waiting for approval (job paused, no runner used)
    E->>R: Notification and Review deployments button
    R->>E: Approve (or reject) with a comment
    E->>W: Secrets released, job proceeds
    W->>E: Deployment recorded as success or failure
```

While the job waits, **no runner is used** and no minutes are billed. If the reviewers do not respond, the job is cancelled after 30 days.

### Setting one up

1. Repository **Settings → Environments → New environment**. Enter a name (for example `production`).
2. Under **Deployment protection rules**, tick **Required reviewers**, add people or teams, and consider **Prevent self-review**.
3. Optionally set a **wait timer**.
4. Under **Deployment branches and tags**, choose **Selected branches and tags** and add the patterns that may deploy.
5. Add environment **secrets** and **variables**.
6. Save.

> **Plans.** Environments, environment secrets and protection rules are available in public repositories on all current plans. In **private** repositories you need GitHub Pro (personal), Team or Enterprise. Required reviewers and wait timers for private repositories need a paid organisation plan. If you cannot see the options, check your plan.

### Design guidance

| Environment | Typical rules |
| --- | --- |
| `dev` | No approval. Deploys automatically from the main branch. |
| `staging` | No approval, or a short wait. Branch rule: main only. |
| `production` | Required reviewers (two roles, such as a release manager and an operations lead), prevent self-review, branch rule: main and release branches only, administrators cannot bypass. |

Keep **production secrets in the production environment**, not at repository level. Then a workflow, a branch or a pull request that never reaches production approval can never read them.

---

## 3. Authenticating to the cloud without stored keys (OIDC)

The old way to let a workflow deploy was to create a cloud user, generate an access key, and store it as a secret. That key lives forever, works from anywhere, and needs manual rotation.

**OpenID Connect (OIDC)** replaces the stored key with a **trust relationship**. The cloud provider is told once: "trust workflows from this GitHub repository and environment". On each run, the job asks GitHub for a signed identity token, and the cloud exchanges it for a **temporary** credential that expires within the hour.

```mermaid
sequenceDiagram
    participant J as Workflow job
    participant G as GitHub OIDC provider
    participant A as AWS (IAM and STS)
    J->>G: Request an identity token (needs id-token: write)
    G-->>J: Signed token (repository, branch, environment, workflow)
    J->>A: Present the token and ask to assume a role
    A->>A: Check the signature and the trust policy conditions
    A-->>J: Temporary credentials (expire in about an hour)
    J->>A: Deploy using the temporary credentials
```

### What makes it safe

- **No long-lived secret** exists to leak or rotate.
- **The trust policy restricts who may use the role.** It checks claims in the token, especially the **subject** (`sub`), which says which repository and which environment, branch or tag the job belongs to.
- **Credentials are short-lived** and scoped to one role.
- **Auditable.** The cloud logs show which role was assumed and when.

### The pieces on AWS

1. **An IAM identity provider** for `https://token.actions.githubusercontent.com`, with the audience `sts.amazonaws.com`. Created once per AWS account.
2. **An IAM role** with a **trust policy** that allows that provider to assume it, **only** for your repository and environment.
3. **A permissions policy** on the role that allows only what the deployment needs.

An example of the trust policy condition (placeholders, not real values):

```json
{
  "Version": "2012-10-17",
  "Statement": [
    {
      "Effect": "Allow",
      "Principal": {
        "Federated": "arn:aws:iam::ACCOUNT_ID:oidc-provider/token.actions.githubusercontent.com"
      },
      "Action": "sts:AssumeRoleWithWebIdentity",
      "Condition": {
        "StringEquals": {
          "token.actions.githubusercontent.com:aud": "sts.amazonaws.com",
          "token.actions.githubusercontent.com:sub": "repo:OWNER/REPOSITORY:environment:production"
        }
      }
    }
  ]
}
```

Important points:

- For a job that uses an environment, the `sub` claim names the **environment**: `repo:OWNER/REPOSITORY:environment:ENVIRONMENT_NAME`. A role restricted to `environment:production` **cannot** be assumed by a job that does not go through the production environment's approvals. This is how GitHub's approval gate becomes an AWS-level control.
- GitHub has introduced a newer subject format that includes numeric IDs for repositories created after a certain date, and organisations can customise subject claims. **Make sure your trust policy matches the format your repository actually uses.** Check the OIDC reference, or print the claims of a test run.
- Use an exact match (`StringEquals`). A wildcard such as `repo:OWNER/REPOSITORY:*` allows every branch, every pull request and every environment in the repository to assume the role.
- Create **separate roles** for staging and production, each with only the permissions it needs.

### The pieces in the workflow

```yaml
permissions:
  id-token: write      # allows the job to request the OIDC token
  contents: read       # still needed for checkout

steps:
  - uses: aws-actions/configure-aws-credentials@v6
    with:
      role-to-assume: ${{ secrets.AWS_ROLE_ARN }}
      aws-region: ${{ vars.AWS_REGION }}
```

- `id-token: write` does **not** give write access to anything in your repository. It only lets the job request the token.
- After this step, the AWS CLI and SDKs in later steps use the temporary credentials automatically.
- The role ARN is not secret in the cryptographic sense (it is only useful together with a valid token), but many teams keep it in a secret or environment variable for flexibility.

### If you must use access keys

Some teams cannot use OIDC yet. Then:

- Create a **dedicated IAM user** used only for this deployment, with the minimum permissions.
- Store the key ID and secret as **environment secrets**, never as repository secrets.
- **Rotate** them on a schedule, and when anyone with access leaves.
- Plan to move to OIDC.

---

## 4. Deployment workflows, approvals and the deployments view

### The pattern: build once, deploy the same build many times

A deployment workflow has these ideas.

1. **Build once.** One job builds and packages the application and uploads the **artifact** (Module 05).
2. **Promote the same artifact.** Each environment's job downloads that exact artifact. You do not rebuild for production, because a rebuild could produce a different result. What you tested in staging is **byte-for-byte** what goes to production.
3. **One job per environment**, in order, using `needs`.
4. **Each deployment job** declares its `environment:`, gets approval if configured, authenticates, deploys and verifies.

```mermaid
flowchart LR
    B[Build and test<br/>upload artifact] --> S[Deploy to staging<br/>environment: staging]
    S --> V{Smoke test<br/>passes?}
    V -- no --> F[Stop. Staging only.]
    V -- yes --> A[Wait for approval<br/>environment: production]
    A --> P[Deploy to production]
    P --> H[Verify health]
```

### A deployment job

```yaml
  deploy-production:
    name: Deploy to production
    needs: [ build, deploy-staging ]
    runs-on: ubuntu-latest
    timeout-minutes: 30
    environment:
      name: production                  # protection rules apply here
      url: ${{ vars.APP_URL }}          # shown as a link in the deployments view
    permissions:
      contents: read
      id-token: write
    concurrency:
      group: deploy-production          # never two production deployments at once
      cancel-in-progress: false         # never cancel a deployment half way
    steps:
      - run: echo "Deploying"
```

Points to remember:

- **`environment:`** is what links the job to the rules, secrets and the deployments view. Without it, none of that applies.
- **`url:`** adds a link to the deployed site in the run and in the environment's history.
- **`concurrency` with `cancel-in-progress: false`** queues deployments instead of cancelling one that is already running (Module 04).
- **`permissions`** are set per job, so only the deployment job gets `id-token: write`.
- **`timeout-minutes`** stops a deployment that hangs.
- The workflow's `on:` is usually a push to the main branch, plus `workflow_dispatch` for a manual deployment.

### Verifying a deployment

A deployment that "completed" is not the same as a deployment that "works". Add a verification step.

- Ask the platform for the application's **health** (for Elastic Beanstalk, the environment health colour).
- Make an HTTP request to a **health or smoke-test URL** and fail the job if it does not return success. A retry helps while the new version starts.
- If verification fails, the job fails, the deployment is recorded as a failure, and the team is told.

### The deployments view

GitHub records every deployment to an environment and shows it in several places.

| Where | What you see |
| --- | --- |
| **Repository main page, "Deployments" in the sidebar** | The environments and the latest deployment of each, with a link to the site |
| **Settings → Environments** (and the environment's own page) | Rules, secrets and variables for each environment |
| **The deployment history** (open an environment from the sidebar) | A timeline: which commit, which workflow run, who started it, who approved, when, and the result |
| **The workflow run page** | A **Review deployments** button when a job waits, and each environment's job with its status |
| **The pull request** | A message when the pull request's branch has been deployed |

Deployment statuses include waiting, queued, in progress, success, failure and inactive (a deployment that has been replaced by a newer one).

### Reviewing a pending deployment

If you are a required reviewer:

1. Open the workflow run (from the notification, or from **Actions**).
2. In the yellow banner **Review pending deployments**, select **Review deployments**.
3. Choose the environment, add a **comment**, and select **Approve and deploy** or **Reject**.
4. Check what you are approving: the commit, the author, the pull request, and the result of the staging deployment and tests.

> **An approval is a control, not a click.** Write a comment that says what you checked. In an audit, the comment, the approver and the time are the evidence.

---

## 5. Release and rollback approach

Plan the way back **before** you go forward.

### Releasing

| Practice | Why |
| --- | --- |
| **Version every build** | A version label that links to the commit and the run (for example `a1b2c3d-42`, short commit plus run number, or a semantic version such as `1.4.2`) lets you answer "what is running in production?" |
| **Tag releases** | A Git tag such as `v1.4.2` marks the exact commit. A **GitHub Release** attaches notes and files to it. |
| **Release notes** | Generated from merged pull requests, so the change record is complete. |
| **Promote, do not rebuild** | The same artifact moves through the environments. |
| **Small, frequent releases** | Small changes are easier to understand, test, approve and undo. |
| **Choose a deployment policy** | How the platform replaces the running version affects risk and downtime (below). |
| **Feature flags** | Ship code switched off and turn it on later, separating deployment from release. |
| **Compatible database changes** | Change the database in steps that work with both the old and the new code, so that rolling back the code is safe. |

### Elastic Beanstalk deployment policies

AWS Elastic Beanstalk can replace the running version in several ways. Pick one to match your tolerance for risk, downtime and cost. The names below are those used by the service.

| Policy | How it behaves | Trade-off |
| --- | --- | --- |
| **All at once** | Replaces the version on every instance together | Fastest. Brief downtime. A bad version affects everyone, and rollback means redeploying. |
| **Rolling** | Updates instances in batches | No full outage, but capacity is reduced while a batch updates. |
| **Rolling with additional batch** | Launches extra instances first to keep full capacity | Safer for capacity, with a small extra cost. |
| **Immutable** | Launches new instances with the new version, checks health, then replaces the old ones | Safest. Slower. On failure the new instances are removed and the old ones are untouched. |
| **Traffic splitting** | Sends a share of traffic to the new version first (canary) | Detects problems with a small audience. Needs a load balancer. |

A related technique is **blue/green**: create a second environment with the new version, test it, and **swap the environment URLs**. Rolling back is another swap.

### Rolling back

A **rollback** returns production to the last known good version. Decide the method in advance and **practise it**.

```mermaid
flowchart TD
    I[Problem detected after deployment] --> Q{Can the previous<br/>version run safely?}
    Q -- yes --> R1[Redeploy the previous version<br/>through the same workflow]
    Q -- "yes, with blue/green" --> R2[Swap back to the old environment]
    Q -- "no, data changed" --> R3[Roll forward with a hot-fix<br/>through the normal pipeline]
    R1 --> V[Verify health]
    R2 --> V
    R3 --> V
    V --> P[Record the incident and the cause]
```

| Method | How | When it fits |
| --- | --- | --- |
| **Redeploy a previous version** | A manual workflow takes a version label and deploys that existing version. With Elastic Beanstalk, previous application versions are kept, so no rebuild is needed. | The fastest, most common method |
| **Re-run the workflow of an older commit** | In **Actions**, open the last good run and use **Re-run all jobs**. The run uses the same commit and the same workflow file as the original, and so rebuilds the same code. | Simple, but depends on the original run still being available and on the dependencies being unchanged |
| **Revert the commit** | Create a revert through a pull request, let CI check it, and deploy as normal | The cleanest history, and the slowest |
| **Blue/green swap** | Swap the environment URLs back | Instant, but costs a second environment |
| **Feature flag off** | Turn the feature off without deploying | Instant, when the change was behind a flag |
| **Roll forward** | Fix the problem and deploy the fix | When rolling back is unsafe, for example after an incompatible data change |

**Rollback rules of thumb**

- **A rollback is also a deployment.** It should use the same workflow, the same authentication, the same approvals (or a fast-track approval that is also recorded) and the same verification.
- **Keep previous versions available.** Do not delete old application versions or artifacts too aggressively.
- **Know the last good version.** The deployments view and the version label tell you.
- **Automate the decision to stop.** A failing health check should stop a rollout early.
- **Write it down.** Every rollback needs a record: what, why, who approved, and the follow-up.

---

## 6. Controls summary for regulated environments

For banking, financial services and insurance, this module's features map directly to common control objectives.

| Control objective | GitHub feature |
| --- | --- |
| **Segregation of duties**: the author is not the approver | Required reviewers with **Prevent self-review** |
| **Authorised changes only** | Protected branches and rulesets (Module 05), plus **deployment branch rules** |
| **Approval evidence** | Deployment history: approver, comment, time, commit, run |
| **Least privilege** | Environment-scoped secrets, per-job `permissions`, separate cloud roles per environment, OIDC trust restricted by environment |
| **No standing credentials** | OIDC with short-lived credentials |
| **Change windows and cooling-off** | **Wait timers** and scheduled or manually started deployments |
| **Repeatability and traceability** | One artifact promoted through environments, version labels linked to commits |
| **Tested recovery** | A rollback workflow that is exercised regularly |
| **Review of the pipeline itself** | Code owners and required reviews on `.github/workflows/` |

> **Anyone who can edit the workflow can change what it does.** A required reviewer protects the *environment*, but a pull request that rewrites the workflow file is also a change to your deployment process. Protect `.github/workflows/` with code owners and required reviews, and restrict who can deploy to production with deployment branch rules.

---

## 7. Lab companion

**Lab: Deploy the sample API to AWS Elastic Beanstalk from a workflow**

Your trainer will say which repository and reach out to your Admin for AWS/Azure Credentials. The lab assumes the course's .NET sample repository: solution `Demoappaz204.sln`, project `Demoappaz204/Demoappaz204.csproj`, default branch `master`. The outline names AWS Elastic Beanstalk. If your class deploys to Azure App Service instead, read the box at the end of this section: the structure of the lab is the same.

**What you will build**

```mermaid
flowchart LR
    P[Push to master] --> B[Build job<br/>publish and zip<br/>upload artifact]
    B --> S[Deploy to staging<br/>no approval]
    S --> A[Approval<br/>required reviewer]
    A --> PR[Deploy to production]
    PR --> RB[Rollback workflow<br/>on demand]
```

### Before you start (trainer or cloud administrator)

These steps happen once, on the AWS side. They are listed here so that you understand what the workflow depends on. Your trainer may already have done them.

1. An **Elastic Beanstalk application** exists, with one or two **environments** (for example `demo-staging` and `demo-production`) using the **.NET on Amazon Linux** platform that matches the sample (.NET 8).
2. An **S3 bucket** is available for application versions. Elastic Beanstalk creates one per region for its own use, named like `elasticbeanstalk-REGION-ACCOUNT_ID`, or you may use your own.
3. The **IAM OIDC identity provider** for GitHub exists in the account (section 3).
4. An **IAM role** exists with a trust policy limited to your repository and the environment name `staging`, and (a second role, or a second condition) for `production`. Its permissions policy allows only what the deployment needs: writing the bundle to the bucket, creating application versions, updating and describing the Elastic Beanstalk environment. For a classroom, a broad managed policy may be used to save time. **Do not do that for real work.**
5. You have the following values: **role ARN**, **AWS region**, **application name**, **environment names**, **S3 bucket** and the **site URL** of each environment.

### Part 1: Environments, secrets and variables

1. In your repository, open **Settings → Environments → New environment** and create **`staging`**. Leave the rules empty, except **Deployment branches and tags: Selected branches** with your default branch.
2. Create **`production`**. Enable **Required reviewers**, add yourself and a colleague (or your trainer), enable **Prevent self-review** if you have a second reviewer, and set **Deployment branches** to the default branch only.
3. Add **environment secrets** to each environment:

   | Name | Value |
   | --- | --- |
   | `AWS_ROLE_ARN` | The role ARN for that environment |

4. Add **environment variables** to each environment:

   | Name | Example (staging) | Notes |
   | --- | --- | --- |
   | `AWS_REGION` | `ap-south-1` | The region of the Beanstalk application |
   | `EB_APPLICATION` | `demo-api` | Elastic Beanstalk application name |
   | `EB_ENVIRONMENT` | `demo-staging` | Different in production |
   | `EB_BUCKET` | `elasticbeanstalk-ap-south-1-123456789012` | Bucket for application versions |
   | `APP_URL` | `http://demo-staging.example.com` | Used for the smoke test and the deployments view |

   All values above are examples. Use the values your trainer gives you.

> Because the same names exist in both environments with different values, **the workflow does not need to change** between staging and production.

### Part 2: The deployment workflow

Create `.github/workflows/deploy-eb.yml` on a branch. Complete the blanks.

```yaml
name: Deploy to Elastic Beanstalk

on:
  push:
    branches: [ ________ ]            # the default branch
  workflow_dispatch:

permissions:
  contents: read

jobs:
  build:
    name: Build bundle
    runs-on: ubuntu-latest
    timeout-minutes: 15
    outputs:
      version-label: ${{ steps.label.outputs.version-label }}
    steps:
      - name: Check out the code
        uses: actions/checkout@v7

      - name: Set up .NET
        uses: actions/setup-dotnet@v5
        with:
          dotnet-version: '________'

      - name: Publish
        run: dotnet publish ________/________.csproj --configuration Release --output publish

      - name: Create the source bundle
        run: |
          cd publish
          zip -r ../app.zip .

      - name: Make a version label
        id: label
        run: echo "version-label=${GITHUB_SHA::7}-${GITHUB_RUN_NUMBER}" >> "$GITHUB_OUTPUT"

      - name: Upload the bundle
        uses: actions/upload-artifact@v7
        with:
          name: app-bundle
          path: app.zip
          if-no-files-found: error
          retention-days: 30

  deploy-staging:
    name: Deploy to staging
    needs: build
    runs-on: ubuntu-latest
    timeout-minutes: 30
    environment:
      name: ________
      url: ${{ vars.APP_URL }}
    permissions:
      contents: read
      id-token: ________              # needed for OIDC
    concurrency:
      group: deploy-staging
      cancel-in-progress: false
    env:
      AWS_REGION: ${{ vars.AWS_REGION }}
      EB_APPLICATION: ${{ vars.EB_APPLICATION }}
      EB_ENVIRONMENT: ${{ vars.EB_ENVIRONMENT }}
      EB_BUCKET: ${{ vars.EB_BUCKET }}
      APP_URL: ${{ vars.APP_URL }}
      VERSION_LABEL: ${{ needs.build.outputs.version-label }}
    steps:
      - name: Download the bundle
        uses: actions/download-artifact@v8
        with:
          name: app-bundle

      - name: Get temporary AWS credentials
        uses: aws-actions/configure-aws-credentials@v6
        with:
          role-to-assume: ${{ secrets.AWS_ROLE_ARN }}
          aws-region: ${{ vars.AWS_REGION }}

      - name: Upload the bundle to S3
        run: aws s3 cp app.zip "s3://${EB_BUCKET}/${EB_APPLICATION}/${VERSION_LABEL}.zip"

      - name: Register the application version
        run: |
          aws elasticbeanstalk create-application-version \
            --application-name "$EB_APPLICATION" \
            --version-label "$VERSION_LABEL" \
            --description "Commit ${GITHUB_SHA}, run ${GITHUB_RUN_NUMBER}" \
            --source-bundle "S3Bucket=${EB_BUCKET},S3Key=${EB_APPLICATION}/${VERSION_LABEL}.zip"

      - name: Deploy the version
        run: |
          aws elasticbeanstalk update-environment \
            --environment-name "$EB_ENVIRONMENT" \
            --version-label "$VERSION_LABEL"

      - name: Wait for the update to finish
        run: aws elasticbeanstalk wait environment-updated --application-name "$EB_APPLICATION" --environment-names "$EB_ENVIRONMENT"

      - name: Check the environment health
        run: |
          health=$(aws elasticbeanstalk describe-environments --environment-names "$EB_ENVIRONMENT" --query 'Environments[0].Health' --output text)
          echo "Health: $health"
          if [ "$health" = "Red" ]; then
            echo "::error::The environment is unhealthy"
            exit 1
          fi

      - name: Smoke test
        run: curl --fail --silent --show-error --retry 5 --retry-delay 10 --retry-all-errors "$APP_URL"

  deploy-production:
    name: Deploy to production
    needs: [ build, deploy-staging ]
    runs-on: ubuntu-latest
    timeout-minutes: 30
    environment:
      name: ________
      url: ${{ vars.APP_URL }}
    permissions:
      contents: read
      id-token: write
    concurrency:
      group: deploy-production
      cancel-in-progress: false
    env:
      # same as staging: copy the env block, steps and checks
      AWS_REGION: ${{ vars.AWS_REGION }}
    steps:
      - run: echo "Copy the steps from the staging job"
```

**What to do**

1. Fill in the blanks. Use the **default branch name**, the **.NET SDK version** for the sample, the **project folder and file name**, the **environment names** and the **`id-token`** permission.
2. For the `deploy-production` job, **copy the `env:` block and the steps from the staging job**. (This duplication is deliberate for now. Module 07 shows how a reusable workflow removes it.)
3. Check it with your editor's YAML support, then commit to a branch and open a pull request.
4. Merge the pull request into the default branch. This push starts the workflow.

**Check yourself**

- Why does the build happen only once?
- Which line makes the production job wait for approval?
- Why do only the deployment jobs have `id-token: write`?

<details>
<summary>Check your work (a possible solution)</summary>

```yaml
name: Deploy to Elastic Beanstalk

on:
  push:
    branches: [ master ]
  workflow_dispatch:

permissions:
  contents: read

jobs:
  build:
    name: Build bundle
    runs-on: ubuntu-latest
    timeout-minutes: 15
    outputs:
      version-label: ${{ steps.label.outputs.version-label }}
    steps:
      - name: Check out the code
        uses: actions/checkout@v7

      - name: Set up .NET
        uses: actions/setup-dotnet@v5
        with:
          dotnet-version: '8.0.x'

      - name: Publish
        run: dotnet publish Demoappaz204/Demoappaz204.csproj --configuration Release --output publish

      - name: Create the source bundle
        run: |
          cd publish
          zip -r ../app.zip .

      - name: Make a version label
        id: label
        run: echo "version-label=${GITHUB_SHA::7}-${GITHUB_RUN_NUMBER}" >> "$GITHUB_OUTPUT"

      - name: Upload the bundle
        uses: actions/upload-artifact@v7
        with:
          name: app-bundle
          path: app.zip
          if-no-files-found: error
          retention-days: 30

  deploy-staging:
    name: Deploy to staging
    needs: build
    runs-on: ubuntu-latest
    timeout-minutes: 30
    environment:
      name: staging
      url: ${{ vars.APP_URL }}
    permissions:
      contents: read
      id-token: write
    concurrency:
      group: deploy-staging
      cancel-in-progress: false
    env:
      AWS_REGION: ${{ vars.AWS_REGION }}
      EB_APPLICATION: ${{ vars.EB_APPLICATION }}
      EB_ENVIRONMENT: ${{ vars.EB_ENVIRONMENT }}
      EB_BUCKET: ${{ vars.EB_BUCKET }}
      APP_URL: ${{ vars.APP_URL }}
      VERSION_LABEL: ${{ needs.build.outputs.version-label }}
    steps:
      - name: Download the bundle
        uses: actions/download-artifact@v8
        with:
          name: app-bundle

      - name: Get temporary AWS credentials
        uses: aws-actions/configure-aws-credentials@v6
        with:
          role-to-assume: ${{ secrets.AWS_ROLE_ARN }}
          aws-region: ${{ vars.AWS_REGION }}

      - name: Upload the bundle to S3
        run: aws s3 cp app.zip "s3://${EB_BUCKET}/${EB_APPLICATION}/${VERSION_LABEL}.zip"

      - name: Register the application version
        run: |
          aws elasticbeanstalk create-application-version \
            --application-name "$EB_APPLICATION" \
            --version-label "$VERSION_LABEL" \
            --description "Commit ${GITHUB_SHA}, run ${GITHUB_RUN_NUMBER}" \
            --source-bundle "S3Bucket=${EB_BUCKET},S3Key=${EB_APPLICATION}/${VERSION_LABEL}.zip"

      - name: Deploy the version
        run: |
          aws elasticbeanstalk update-environment \
            --environment-name "$EB_ENVIRONMENT" \
            --version-label "$VERSION_LABEL"

      - name: Wait for the update to finish
        run: aws elasticbeanstalk wait environment-updated --application-name "$EB_APPLICATION" --environment-names "$EB_ENVIRONMENT"

      - name: Check the environment health
        run: |
          health=$(aws elasticbeanstalk describe-environments --environment-names "$EB_ENVIRONMENT" --query 'Environments[0].Health' --output text)
          echo "Health: $health"
          if [ "$health" = "Red" ]; then
            echo "::error::The environment is unhealthy"
            exit 1
          fi

      - name: Smoke test
        run: curl --fail --silent --show-error --retry 5 --retry-delay 10 --retry-all-errors "$APP_URL"

  deploy-production:
    name: Deploy to production
    needs: [ build, deploy-staging ]
    runs-on: ubuntu-latest
    timeout-minutes: 30
    environment:
      name: production
      url: ${{ vars.APP_URL }}
    permissions:
      contents: read
      id-token: write
    concurrency:
      group: deploy-production
      cancel-in-progress: false
    env:
      AWS_REGION: ${{ vars.AWS_REGION }}
      EB_APPLICATION: ${{ vars.EB_APPLICATION }}
      EB_ENVIRONMENT: ${{ vars.EB_ENVIRONMENT }}
      EB_BUCKET: ${{ vars.EB_BUCKET }}
      APP_URL: ${{ vars.APP_URL }}
      VERSION_LABEL: ${{ needs.build.outputs.version-label }}
    steps:
      - name: Download the bundle
        uses: actions/download-artifact@v8
        with:
          name: app-bundle

      - name: Get temporary AWS credentials
        uses: aws-actions/configure-aws-credentials@v6
        with:
          role-to-assume: ${{ secrets.AWS_ROLE_ARN }}
          aws-region: ${{ vars.AWS_REGION }}

      - name: Upload the bundle to S3
        run: aws s3 cp app.zip "s3://${EB_BUCKET}/${EB_APPLICATION}/${VERSION_LABEL}.zip"

      - name: Register the application version
        run: |
          aws elasticbeanstalk create-application-version \
            --application-name "$EB_APPLICATION" \
            --version-label "$VERSION_LABEL" \
            --description "Commit ${GITHUB_SHA}, run ${GITHUB_RUN_NUMBER}" \
            --source-bundle "S3Bucket=${EB_BUCKET},S3Key=${EB_APPLICATION}/${VERSION_LABEL}.zip"

      - name: Deploy the version
        run: |
          aws elasticbeanstalk update-environment \
            --environment-name "$EB_ENVIRONMENT" \
            --version-label "$VERSION_LABEL"

      - name: Wait for the update to finish
        run: aws elasticbeanstalk wait environment-updated --application-name "$EB_APPLICATION" --environment-names "$EB_ENVIRONMENT"

      - name: Check the environment health
        run: |
          health=$(aws elasticbeanstalk describe-environments --environment-names "$EB_ENVIRONMENT" --query 'Environments[0].Health' --output text)
          echo "Health: $health"
          if [ "$health" = "Red" ]; then
            echo "::error::The environment is unhealthy"
            exit 1
          fi

      - name: Smoke test
        run: curl --fail --silent --show-error --retry 5 --retry-delay 10 --retry-all-errors "$APP_URL"
```

This workflow was checked for syntax but **was not run against a real AWS account**. Elastic Beanstalk platform details, bucket names, IAM permissions and command output can differ in your account, so read errors carefully. The sample is a Razor Pages web application. If your Beanstalk environment uses a different platform or a `Procfile`, adapt the packaging step.

</details>

### Part 3: Run it and approve it

1. Open **Actions** and watch the run. The **build** job runs first. Download the **app-bundle** artifact from the run page to see what was packaged.
2. Open the **Deploy to staging** job. In the log of the **Get temporary AWS credentials** step, find the role that was assumed. No key is stored anywhere.
3. When staging succeeds, the **production** job shows **Waiting**. A yellow banner appears: **Review pending deployments**.
4. **If you are the person who started the run and you are also the reviewer**, and *Prevent self-review* is on, you cannot approve. Ask your colleague to review. Note what happens.
5. As the reviewer, select **Review deployments**, select **production**, write a comment, and **Approve and deploy**.
6. When the job finishes, open the **Deployments** view on the repository's main page. Find the history for both environments: commit, time, approver and result.
7. Open the site URL for each environment and confirm the deployed version.

**Record what you see**

| Question | Answer |
| --- | --- |
| Which version label did staging receive? | |
| Which version label did production receive? Is it the same? | |
| Who approved, and what was their comment? | |
| How long did production wait for approval? Was a runner used while waiting? | |
| Which role did each job assume? | |

### Part 4: Prove the guard rails

Try each of these, and note what happens.

| Experiment | Expected result |
| --- | --- |
| Run the workflow manually from a **feature branch** (Run workflow, choose the branch) | The deployment jobs are blocked by the **deployment branch rule** |
| Temporarily change the `environment` in the production job to `staging` | The job runs with staging secrets and no approval. This shows why the environment name matters, and why `.github/workflows/` needs protection. Revert it. |
| Remove `id-token: write` from a deployment job | The credentials step fails because the token cannot be requested |
| Reject a production approval | The job fails and the deployment is recorded as rejected |

### Part 5: Add a rollback

Create `.github/workflows/rollback-eb.yml`. It redeploys an **existing** application version without rebuilding.

```yaml
name: Roll back Elastic Beanstalk

on:
  workflow_dispatch:
    inputs:
      target:
        description: Environment to roll back
        type: choice
        options: [ staging, production ]
        required: true
      version-label:
        description: Existing application version label to redeploy
        type: string
        required: true

permissions:
  contents: read

jobs:
  rollback:
    name: Roll back ${{ inputs.target }}
    runs-on: ubuntu-latest
    timeout-minutes: 30
    environment: ${{ inputs.target }}
    permissions:
      contents: read
      id-token: write
    concurrency:
      group: deploy-${{ inputs.target }}
      cancel-in-progress: false
    env:
      AWS_REGION: ${{ vars.AWS_REGION }}
      EB_APPLICATION: ${{ vars.EB_APPLICATION }}
      EB_ENVIRONMENT: ${{ vars.EB_ENVIRONMENT }}
      TARGET_VERSION: ${{ inputs.version-label }}
    steps:
      - name: Check the version label
        run: |
          if ! [[ "$TARGET_VERSION" =~ ^[A-Za-z0-9._-]+$ ]]; then
            echo "::error::The version label contains unexpected characters"
            exit 1
          fi

      - name: Get temporary AWS credentials
        uses: aws-actions/configure-aws-credentials@v6
        with:
          role-to-assume: ${{ secrets.AWS_ROLE_ARN }}
          aws-region: ${{ vars.AWS_REGION }}

      - name: Show the current and the available versions
        run: |
          aws elasticbeanstalk describe-environments --environment-names "$EB_ENVIRONMENT" --query 'Environments[0].VersionLabel' --output text
          aws elasticbeanstalk describe-application-versions --application-name "$EB_APPLICATION" --query 'ApplicationVersions[].VersionLabel' --output text

      - name: Redeploy the chosen version
        run: |
          aws elasticbeanstalk update-environment \
            --environment-name "$EB_ENVIRONMENT" \
            --version-label "$TARGET_VERSION"

      - name: Wait for the update to finish
        run: aws elasticbeanstalk wait environment-updated --application-name "$EB_APPLICATION" --environment-names "$EB_ENVIRONMENT"

      - name: Show the result
        run: aws elasticbeanstalk describe-environments --environment-names "$EB_ENVIRONMENT" --query 'Environments[0].[Health,VersionLabel]' --output text
```

1. Merge the rollback workflow into the default branch (a `workflow_dispatch` button needs the file there).
2. Make a small, visible change to the application (for example change a heading), merge it, and let the pipeline deploy it to staging (and production, with approval).
3. Choose a **bad deployment** scenario and roll back: run **Roll back Elastic Beanstalk**, choose `production`, and enter the **previous** version label.
4. Approve the deployment as the reviewer.
5. Confirm that the site shows the older content, and that the deployments view recorded the rollback.

**Think about it**

- Why does the rollback workflow also use `environment:`?
- Why is the version label validated, and why is it passed through `env:`?
- How long did the rollback take compared with a full pipeline run? What does that tell you about when to use it?
- What would you need to check before rolling back if the new version had changed the database?

**Stretch**

- Add a **wait timer** of one minute to `production` and watch the effect.
- Restrict the production role's trust policy to `environment:production` only, and confirm that a staging job cannot assume it.
- Create a GitHub Release for the deployed commit with generated notes: `gh release create v1.0.0 --generate-notes`.

> **If your class deploys to Azure App Service instead of AWS.** The structure is identical: one build job, one job per environment, the same environment rules, OIDC instead of keys, and a smoke test. Replace the AWS steps with the Azure equivalents. The `azure/login` action takes a client ID, tenant ID and subscription ID (store them as environment secrets or variables), and needs `id-token: write`. The `azure/webapps-deploy` action then deploys the zip package.
>
> ```yaml
> name: Deploy to Azure
> on: workflow_dispatch
> permissions:
>   contents: read
> jobs:
>   deploy:
>     runs-on: ubuntu-latest
>     environment: staging
>     permissions:
>       contents: read
>       id-token: write
>     steps:
>       - uses: actions/download-artifact@v8
>         with:
>           name: app-bundle
>       - uses: azure/login@v3
>         with:
>           client-id: ${{ secrets.AZURE_CLIENT_ID }}
>           tenant-id: ${{ secrets.AZURE_TENANT_ID }}
>           subscription-id: ${{ secrets.AZURE_SUBSCRIPTION_ID }}
>       - uses: azure/webapps-deploy@v3
>         with:
>           app-name: ${{ vars.AZURE_WEBAPP_NAME }}
>           package: app.zip
> ```
>
> Azure's **federated credential** plays the part of the AWS trust policy, and its subject can name the environment in the same way.

---

## 8. Reference: glossary, cheat sheet, self-check

### Glossary

| Term | Meaning |
| --- | --- |
| **Secret** | An encrypted value for sensitive data, read with `secrets.NAME` |
| **Variable** | A plain-text configuration value, read with `vars.NAME` |
| **Environment** | A named deployment target with its own rules, secrets and variables |
| **Protection rule** | A condition that must be met before a job that uses an environment can run |
| **Required reviewer** | A person or team that must approve a deployment |
| **Prevent self-review** | A setting that stops the person who started a deployment from approving it |
| **Wait timer** | A delay before a deployment proceeds |
| **Deployment branch rule** | A restriction on which branches or tags can deploy to an environment |
| **Deployments view** | GitHub's record of deployments per environment |
| **OIDC** | OpenID Connect, a way for a workflow to obtain short-lived cloud credentials without stored keys |
| **Subject (`sub`) claim** | The part of the identity token that says which repository and environment, branch or tag the job belongs to |
| **Trust policy** | The cloud role rule that decides which identities may assume it |
| **Artifact promotion** | Deploying the same built package to each environment in turn |
| **Smoke test** | A quick check that the deployed application responds |
| **Application version** | In Elastic Beanstalk, a labelled, stored copy of a deployable bundle |
| **Deployment policy** | How Elastic Beanstalk replaces the running version: all at once, rolling, immutable and others |
| **Blue/green** | Two environments, with traffic switched from the old to the new |
| **Rollback** | Returning to the last known good version |
| **Roll forward** | Fixing a problem with a new deployment instead of going back |
| **Separation of duties** | The person who makes a change is not the person who approves it |

### Cheat sheet

```yaml
jobs:
  deploy:
    runs-on: ubuntu-latest
    needs: build
    timeout-minutes: 30
    environment:
      name: production               # rules, secrets and variables of this environment
      url: ${{ vars.APP_URL }}
    permissions:
      contents: read
      id-token: write                # OIDC
    concurrency:
      group: deploy-production
      cancel-in-progress: false
    steps:
      - uses: actions/download-artifact@v8
        with:
          name: app-bundle
      - uses: aws-actions/configure-aws-credentials@v6
        with:
          role-to-assume: ${{ secrets.AWS_ROLE_ARN }}
          aws-region: ${{ vars.AWS_REGION }}
```

| Need | Use |
| --- | --- |
| Store a credential | A **secret**, in the narrowest scope that works (environment) |
| Store a setting | A **variable** |
| Different values per stage | Same name in each environment |
| Require a person to approve | Environment **required reviewers** |
| Stop the author approving their own change | **Prevent self-review** |
| Restrict where production can be deployed from | **Deployment branches and tags** |
| Avoid stored cloud keys | **OIDC** with `id-token: write` |
| Show a link to the site | `environment.url` |
| Avoid two deployments at once | `concurrency` with `cancel-in-progress: false` |
| Go back quickly | A **rollback workflow** that redeploys a previous version |

### Self-check

Answer without looking, then check below.

1. What is the difference between a secret and a variable? Give one example of each.
2. If a secret with the same name exists at organisation, repository and environment level, which value does the job get?
3. When are environment secrets made available to a job?
4. How many required reviewers can an environment have, and how many must approve?
5. What does **Prevent self-review** do, and which control objective does it support?
6. What does a wait timer cost in runner minutes?
7. Why should you deploy the same artifact to production that you deployed to staging, instead of rebuilding?
8. What does `id-token: write` allow, and what does it not allow?
9. Why is a trust policy limited to `environment:production` more secure than one that allows every branch of the repository?
10. Name two rollback methods and one situation in which rolling back is unsafe.
11. A required reviewer is about to approve a production deployment. What should they check first?
12. Why is it risky if someone can change the workflow file in a pull request, even when production has required reviewers?

**Answers**

1. A secret holds sensitive data in encrypted form and is masked in logs, for example an API key. A variable holds a non-sensitive setting in plain text, for example the region name.
2. The environment-level value. The most specific level wins (environment, then repository, then organisation).
3. Only when a job that uses the environment starts, which is after its protection rules (approvals, wait timer, branch rules) pass.
4. Up to six people or teams, and one approval is enough.
5. It stops the person who started the deployment from approving it, even if they are listed as a reviewer. It supports separation of duties.
6. Nothing. The job waits without using a runner, and the waiting time is not billed.
7. A rebuild could differ from what was tested, for example through changed dependencies. Promoting the same artifact means production runs exactly what was tested in staging.
8. It allows the job to request an OIDC identity token from GitHub. It does not give write access to the repository or to any cloud resource.
9. A job can only obtain the production role if it runs through the production environment, so it must pass the approvals. A repository-wide wildcard lets any branch or pull request assume the role.
10. For example: redeploy a previous version, swap blue/green environments, revert the commit, switch off a feature flag. Rolling back is unsafe when the new version has made data or schema changes that the old version cannot work with. In that case roll forward with a fix.
11. The commit and pull request being deployed, who authored it, whether the build and tests passed, and whether staging was deployed and verified.
12. The pull request could change the job, for example to use another environment, skip a check or deploy something else. The rule on the environment guards the environment, not the content of the workflow. Protect the workflow folder with code owners and required reviews.

### Key takeaways

- **Secrets** are for sensitive values and **variables** for settings. Use the narrowest scope. The most specific level wins.
- An **environment** is a deployment target with its own rules, secrets and variables. A job opts in with `environment:`.
- **Required reviewers**, **prevent self-review**, **wait timers** and **deployment branch rules** turn a deployment into a controlled, evidenced change.
- Prefer **OIDC** to stored cloud keys. Restrict the cloud trust policy to your repository **and environment**.
- **Build once, promote the same artifact.** Verify every deployment with a health check or smoke test.
- The **deployments view** is your record of what was deployed, when, by whom and who approved.
- **Plan and practise the rollback** before you need it. A rollback is also a deployment and should be controlled and recorded.
- Protect the workflow files themselves, because they define what the pipeline can do.

### Where to read more

- Secrets reference: <https://docs.github.com/en/actions/reference/security/secrets>
- Deployments and environments reference: <https://docs.github.com/en/actions/reference/workflows-and-actions/deployments-and-environments>
- Managing environments for deployment: <https://docs.github.com/en/actions/how-tos/deploy/configure-and-manage-deployments/manage-environments>
- OpenID Connect in AWS: <https://docs.github.com/en/actions/how-tos/secure-your-work/security-harden-deployments/oidc-in-aws>
- The AWS credentials action: <https://github.com/aws-actions/configure-aws-credentials>
- Deploying .NET Core on Linux to Elastic Beanstalk: <https://docs.aws.amazon.com/elasticbeanstalk/latest/dg/dotnet-linux-quickstart.html>
- Bundling .NET Core on Linux applications: <https://docs.aws.amazon.com/elasticbeanstalk/latest/dg/dotnet-linux-platform-bundle-app.html>
- GitHub Well-Architected: <https://wellarchitected.github.com/>
