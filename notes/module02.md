# GitHub Copilot: Student Notes (Module 02)

These notes cover the theory from Module 02. Use them to revise after the session and as a companion to the two labs. GitHub Copilot changes quickly: plan names, model lists, menu names and preview features move often. Where something is likely to change, the notes say so, and the *Where to read more* section lists the official pages that are kept up to date.

**What this module covers**

1. What GitHub Copilot is, and the plans and editions available to teams
2. Code completions and inline suggestions in the IDE
3. Copilot Chat: asking, explaining, fixing and generating tests for code
4. Agent mode and Copilot in the cloud for multi-step tasks, with human review of every change
5. Customising Copilot with repository custom instructions, prompt files and custom agents
6. Prompting techniques and providing context to get better results
7. Responsible use: reviewing suggestions, security considerations and organisation policies

**Contents**

- [1. What GitHub Copilot is](#1-what-github-copilot-is)
- [2. Code completions and inline suggestions](#2-code-completions-and-inline-suggestions)
- [3. Copilot Chat](#3-copilot-chat)
- [4. Agent mode and Copilot in the cloud](#4-agent-mode-and-copilot-in-the-cloud)
- [5. Customising Copilot](#5-customising-copilot)
- [6. Prompting techniques and context](#6-prompting-techniques-and-context)
- [7. Responsible use](#7-responsible-use)
- [8. Lab companion](#8-lab-companion)
- [9. Reference: glossary, commands, self-check](#9-reference-glossary-commands-self-check)

---

## 1. What GitHub Copilot is

**GitHub Copilot** is an AI assistant for software work. You describe what you want in code or in plain language, and it suggests code, explains code, finds mistakes, writes tests and, in its more advanced forms, carries out multi-step tasks on its own.

Copilot is built on large language models. A language model predicts what is most likely to come next, based on patterns it learned from a very large amount of text and code, and on the context you give it. This has two consequences you should remember for the whole module:

- It is very good at **common patterns** and at **first drafts**.
- It can be **confidently wrong**. It does not run your code or know your business rules unless you tell it and check.

> **Remember:** Copilot is an assistant, not an authority. You are responsible for every line you accept.

### Where you can use it

| Surface | What you get |
| --- | --- |
| **IDEs**: Visual Studio Code, Visual Studio, JetBrains IDEs, Xcode, Eclipse, and others | Inline suggestions, Copilot Chat, agent mode, edit actions in the editor |
| **github.com** | Copilot Chat, code review on pull requests, assigning work to the cloud agent |
| **GitHub Mobile** | Copilot Chat on a phone |
| **Command line** | Copilot CLI for working with Copilot from a terminal |

### Plans and editions

Copilot is licensed per user (a *seat*). The plans fall into two groups.

| Group | Plans | Who they are for |
| --- | --- | --- |
| **Individual** | Copilot Free, Copilot Student, Copilot Pro, Copilot Pro+ (and, in the newest documentation, higher individual tiers) | One person, on a personal account. Higher plans give more usage and access to more models. |
| **For teams** | **Copilot Business** and **Copilot Enterprise** | Organizations and enterprises. They add central management, policy control and extra privacy and governance features. |

**For teams, the two editions are:**

- **Copilot Business**: for organizations on GitHub Free or GitHub Team, or enterprises on GitHub Enterprise Cloud. It gives an organization owner central control over who gets a seat and which Copilot features and policies apply.
- **Copilot Enterprise**: for enterprises on GitHub Enterprise Cloud. It includes everything in Business plus additional enterprise-grade capabilities. Enterprise owners can assign Copilot Business or Copilot Enterprise to individual organizations in the enterprise.

Points to remember about plans:

- The **cloud agent** (section 4) is part of the paid plans.
- If you are assigned a seat through an organization, that seat replaces a personal paid plan, and the **organization's policies win**. You can no longer change settings such as *suggestions matching public code* yourself.
- Copilot is **not currently available on GitHub Enterprise Server**.
- Plan names, usage allowances, available models and whether new sign-ups are open for a given plan **change often**. Check the official plans page before you make a purchasing decision for a team.

### How a team starts

1. An organization owner (or enterprise owner) chooses a plan and assigns **seats** to users or teams.
2. The owner sets **policies**: which features are on (for example, Chat, agent mode, the cloud agent, which models), and whether suggestions that match public code are blocked.
3. Developers install the Copilot extension in their IDE and sign in with the GitHub account that has the seat.
4. The team adds **repository custom instructions** (section 5) so that Copilot follows the team's standards.

---

## 2. Code completions and inline suggestions

**Inline suggestions** are Copilot's original feature. As you type in the editor, Copilot shows a grey suggestion ("ghost text") that continues your line, finishes a function or writes a whole block.

| Action | Default key (VS Code) |
| --- | --- |
| Accept the suggestion | `Tab` |
| Dismiss the suggestion | `Esc` |
| See the next or previous alternative | `Alt` + `]` and `Alt` + `[` (`Option` on macOS) |
| Accept the next edit suggestion | `Tab` again, when an edit suggestion is shown |

Keys differ between IDEs and can be changed. The Copilot commands in your IDE's menu are the reliable guide.

**Next edit suggestions** go one step further. After you make a change, Copilot predicts the *next* edit you are likely to make, such as renaming the same variable in another place, and lets you jump to it with `Tab`.

### What Copilot looks at

Copilot builds its suggestion from the **context** around your cursor: the current file, code above and below the cursor, and other relevant files, including tabs you have open. It does not see your intent. It sees your text.

### Getting better suggestions

- **Write a comment first.** A clear comment above a function is a prompt:

  ```csharp
  // Return true if the account number has exactly 12 digits and no spaces.
  ```

- **Use meaningful names.** `CalculateMonthlyInterest(decimal principal, decimal annualRate)` guides Copilot far better than `calc(a, b)`.
- **Keep functions small** and focused on one thing.
- **Open related files.** If the interface, the model class or an existing similar method is open in another tab, suggestions follow your conventions.
- **Give an example.** One example input and output in a comment often fixes the format.
- **Reject and retry.** If a suggestion is wrong, dismiss it, add detail to your comment, and trigger it again.

### Limits

Suggestions can be incomplete, outdated, insecure or simply wrong for your situation. Read each one before you press `Tab`. Typing out the idea yourself and letting Copilot finish it keeps you in control of the design.

---

## 3. Copilot Chat

**Copilot Chat** is the conversational side of Copilot. You open the Chat view in the IDE (or use github.com) and talk to it in natural language. It can answer with text and code, and it can reference the files you point it at.

### The four everyday jobs

| Job | What you do | Example prompt |
| --- | --- | --- |
| **Ask** | Question about code or technology | `Where is the home page handled in this project?` |
| **Explain** | Understand unfamiliar code | Select the code, then `/explain` |
| **Fix** | Find and correct a problem | Select the code, then `/fix`, or paste the error message |
| **Generate tests** | Get unit tests for existing code | Select a method, then `/tests` |

### Modes in the IDE

Chat in an IDE offers several **modes**, chosen from a drop-down at the bottom of the Chat view. Which ones you see depends on your IDE and on your organization's settings.

| Mode | What it does | Use it when |
| --- | --- | --- |
| **Ask** | Answers questions and shows code suggestions. Does not change your files by itself. | You want to understand something or explore an idea. |
| **Edit** | Makes controlled edits to the files you choose. You review each change. | You know exactly which files should change. |
| **Agent** | Works on its own through several steps, across files, and can run commands and tests. | The task is larger and you will review the result. (Section 4.) |
| **Plan** | Produces a detailed implementation plan before any code is written. | You want to agree the approach first. |

### Slash commands

Type `/` in the chat box to see shortcuts for common tasks.

| Command | What it does |
| --- | --- |
| `/explain` | Explains how the selected or active code works |
| `/fix` | Proposes a fix for problems in the selected code |
| `/tests` | Generates unit tests for the selected code |
| `/doc` | Adds documentation comments |
| `/optimize` | Analyses and improves the running time of the selected code |
| `/clear` | Starts a new chat session |
| `/help` | Quick reference to using Copilot |

The list differs a little between IDEs and versions. Typing `/` shows what your IDE supports.

### Giving context in chat

Copilot answers better when you point it at the right material.

| Tool | Meaning |
| --- | --- |
| **Selection** | Highlight code before you ask. Copilot focuses on it. |
| `#file` | Attach a specific file |
| `#selection` | Refer to the highlighted code |
| `#codebase` | Let Copilot search the project for relevant code |
| `#git` | Refer to Git changes |
| `@workspace` | Ask about the whole project |
| **Add Context** button | Attach files, symbols or images from a menu |
| **Images** | Paste or drag a screenshot or a UI mock-up into the chat and ask about it |

On github.com you can attach repositories, files, issues and pull requests as context by typing `@` in the prompt.

### An example conversation

> **You:** Open Demopappaz204/Pages/Index.cshtml.cs file and prompt `/explain`
>
> **Copilot:** Explains what the class and its constructor do.
>
> **You:** `What happens if the logger is null? Show me a unit test for that. Use xUnit.`
>
> **Copilot:** Suggests a test.


Each message builds on the previous one. Treat chat as a conversation you steer, not a one-shot question.

### Chat can also help with security alerts

On github.com, Copilot Chat can help you understand and fix alerts from GitHub's security features. A question such as *How would I fix this alert?* is a good starting point.

---

## 4. Agent mode and Copilot in the cloud

The earlier features answer one request at a time. **Agents** take a goal, plan the steps, make changes in several files, run commands, check the results and keep going until they think they are done. The more freedom you give, the more important your review becomes.

```mermaid
flowchart LR
    A[Inline suggestions<br/>you type, Copilot finishes] --> B[Chat<br/>you ask, Copilot answers]
    B --> C[Agent mode in the IDE<br/>Copilot works through steps<br/>on your machine]
    C --> D[Cloud agent on GitHub<br/>Copilot works in the background<br/>and opens a pull request]
    style A fill:#e8f1fb,stroke:#378ADD
    style B fill:#e8f1fb,stroke:#378ADD
    style C fill:#fdf1e0,stroke:#EF9F27
    style D fill:#fbe9e9,stroke:#E24B4A
```

*Left to right, Copilot gets more autonomy and you need more careful review.*

### Agent mode in your IDE

In agent mode you give Copilot a goal such as *Add input validation to the account form and update the tests*. Copilot then:

1. Works out which files are involved, searching the project for itself.
2. Edits one or more files.
3. Can run terminal commands and tests, read the output and correct itself.
4. Shows you what it changed and asks permission before it uses sensitive tools.

You review every change in the editor, and you can undo it. Your organization's administrator may have turned agent mode off, in which case you will not see it in the mode list.

Agents can be extended with extra tools through the **Model Context Protocol (MCP)**, an open standard for connecting an agent to other systems, such as a ticketing system or database. Treat every tool you connect as something that can read data or take action, and approve only tools your organization allows.

### The cloud agent (Copilot in the cloud)

The **Copilot cloud agent** (earlier called the *coding agent*) works **on GitHub**, in the background, while you do something else. You give it a task. It runs in a secure, temporary development environment powered by GitHub Actions, makes the change on its own branch and opens a **pull request** for you to review.

**How it works**

1. **You give it a task**, in one of these ways:
   - **Assign an issue to Copilot**, as you would assign it to a teammate. This always produces a pull request.
   - Start a session from the **agents tab or panel** on github.com, from **Copilot Chat**, or from your IDE.
   - Mention `@copilot` in a comment on an existing pull request to ask for changes.
2. Copilot analyses the task and your repository.
3. It creates a branch (its name starts with `copilot/`), commits changes and opens a **draft pull request** linked to the issue.
4. When it finishes, it **requests your review**.
5. You review the pull request like any other. Leave comments, and Copilot makes further changes.

```mermaid
flowchart LR
    I[Issue assigned to Copilot] --> A[Cloud agent works<br/>in a temporary environment]
    A --> B[Branch copilot/...<br/>and draft pull request]
    B --> R[Human review<br/>comments and checks]
    R -- changes requested --> A
    R -- approved --> M[Merge by a person]
```

**Things to know**

- It is a **good fit** for well-defined, bounded tasks: a small bug fix, adding tests, updating documentation, a contained feature, a dependency update.
- It is a **poor fit** for vague requests, large cross-cutting redesigns, and work in sensitive areas such as authentication, payments or cryptography, unless an expert specifies it carefully and reviews every line.
- **New information goes on the pull request.** Later comments on the original issue are not seen by the agent.
- **Your normal controls still apply.** Branch protection, required reviews and required status checks work the same way for its pull request as for anyone's.
- **Workflows do not start automatically** when the agent pushes to its pull request. A person must click **Approve and run workflows** in the pull request. This is a deliberate safety step.
- It can be switched on or off by your administrator, and it works with repositories where it has been enabled. Check that it is enabled before you plan a lab around it.
- Its pull request records which **custom agent** (section 5) was used.

### Choosing the right tool

| Task | Good choice |
| --- | --- |
| Finish the line or function I am typing | Inline suggestions |
| Understand this code | Chat, `/explain` |
| Write tests for this method | Chat, `/tests` |
| Change three known files in a controlled way | Edit mode |
| Add a feature that touches several files, and I will watch | Agent mode |
| A small, well-defined backlog issue, while I work on something else | Cloud agent |

> **Human review of every change.** However the work was produced, a person must read the diff, run the tests and take responsibility before anything is merged. Agents speed up the drafting. They do not remove the review.

---

## 5. Customising Copilot

Out of the box, Copilot knows general programming. It does not know that your team uses xUnit, that logging goes through a particular wrapper, or that secrets must never be hard-coded. Customisation fixes that without repeating yourself in every prompt.

There are three main tools, plus two that apply across a whole organization.

```mermaid
flowchart TD
    A[Customising Copilot] --> B[Custom instructions<br/>always-on rules]
    A --> C[Prompt files<br/>reusable tasks you start on demand]
    A --> D[Custom agents<br/>a specialist with its own role]
    B --> B1[Repository-wide<br/>.github/copilot-instructions.md]
    B --> B2[Path-specific<br/>.github/instructions/*.instructions.md]
    B --> B3[Agent instructions<br/>AGENTS.md]
    B --> B4[Personal and organization instructions]
    C --> C1[.github/prompts/*.prompt.md]
    D --> D1[.github/agents/*.agent.md]
```

### Repository custom instructions

**Custom instructions** are Markdown files that Copilot reads automatically and adds to your requests. You write them once. They apply to every request that fits.

| Type | Location | Applies to |
| --- | --- | --- |
| **Repository-wide** | `.github/copilot-instructions.md` | Every request in the repository |
| **Path-specific** | `.github/instructions/NAME.instructions.md` (files may be in sub-folders) | Only the files that match the `applyTo` pattern in the file's header |
| **Agent instructions** | `AGENTS.md` (can exist in several folders; the nearest one to the file being worked on takes precedence) | AI agents. Supported by Copilot features that read agent instructions, and by other AI tools too. |
| **Personal instructions** | Your account settings on GitHub.com | Your own requests, in every repository |
| **Organization instructions** | Set by an organization owner | Everyone in the organization |

Which Copilot features read which files differs by IDE and surface. VS Code supports the repository-wide file, path-specific files and agent instructions. Some IDEs support only the single repository-wide file. Check the documentation for your IDE.

**What makes good instructions**

- Short, specific and written as plain rules.
- Say how to **build and test** the project, so an agent can check its own work.
- Name the **tools and conventions** you use.
- State **security rules** that must always hold.
- Avoid vague wishes such as *write good code*, long essays and contradictory rules. When instructions conflict, Copilot's choice between them is not predictable.
- Never put secrets or customer data in the file. It is shared with everyone who can read the repository.

**Example: `.github/copilot-instructions.md`**

```markdown
# Copilot instructions for this repository

## Project
ASP.NET Core 8 Razor Pages web application. The solution file is `Demoappaz204.sln`
and the application code is in the `Demoappaz204/` folder.

## Build and test
- Build: `dotnet build Demoappaz204.sln`
- Test: `dotnet test Demoappaz204.sln`

## Coding conventions
- Use nullable reference types. Do not suppress warnings without a comment.
- Use constructor dependency injection.
- Public methods have XML documentation comments.
- Write tests with xUnit and name them `Method_Scenario_ExpectedResult`.

## Security
- Never hard-code secrets, keys or connection strings. Use configuration.
- Validate and encode all user input.

## Working style
- Keep changes small and focused.
- Add or update tests for every change.
```

**Example: a path-specific file, `.github/instructions/csharp.instructions.md`**

```markdown
---
applyTo: "**/*.cs"
---
Use file-scoped namespaces. Methods that return a Task end with `Async`.
Prefer `var` only when the type is obvious from the right-hand side.
```

### Prompt files

A **prompt file** is a saved, reusable prompt for a task you do again and again, such as *review this code for security problems* or *write the pull request description*. Where custom instructions are always on, a prompt file runs **only when you ask for it**.

- Stored as `NAME.prompt.md`, normally in `.github/prompts/`.
- You run it from the chat box, for example by typing `/` and picking it. The file name becomes the command name.
- Can include a short header (for example a description), reusable wording and references to files.
- Available in **VS Code, Visual Studio and JetBrains IDEs**. At the time of writing, prompt files are described as a public preview feature, so details can change.

**Example: `.github/prompts/security-review.prompt.md`**

```markdown
---
description: Review the selected code for security problems
---
Review the selected code for security problems. Check input validation, output encoding,
secrets in code, error handling, and logging of sensitive data.
List each finding with a severity and a suggested fix. Do not change any code.
```

### Custom agents

A **custom agent** is a specialist version of Copilot with its own role, instructions and (optionally) set of tools. For example, a *security reviewer* that only reads and reports, or a *test writer* that follows your testing standard.

- Defined in a Markdown file with a short header, named `NAME.agent.md`.
- Repository level: `.github/agents/`. Organization or enterprise level: in the organization's `.github` or `.github-private` repository, so the agent is available to many repositories.
- You choose the agent from the agents drop-down when you give a task, or assign an issue to it.
- When the cloud agent opens a pull request, the description notes which custom agent was used.

**Example: `.github/agents/security-reviewer.agent.md`**

```markdown
---
name: security-reviewer
description: Reviews code and pull requests for security problems and reports findings only.
---
You are a security reviewer for an ASP.NET Core application used in a regulated
financial environment.

- Look for injection, broken access control, secrets in code, unsafe deserialisation,
  weak error handling and logging of personal data.
- Report each finding with the file, the line, the risk and a suggested fix.
- Do not edit files. Do not approve changes. A human makes the decision.
```

The available header fields and tool names can differ between GitHub.com and each IDE. Check the current documentation for the surface you use.

### Choosing between them

| You want | Use |
| --- | --- |
| Rules that should *always* apply in this repository | Custom instructions |
| Rules for only some file types or folders | Path-specific instructions |
| A task you repeat on demand | Prompt file |
| A specialist with a focused role you can hand work to | Custom agent |
| Rules for the whole company | Organization instructions, and organization-level custom agents |

---

## 6. Prompting techniques and context

A **prompt** is the instruction you give Copilot. **Context** is everything else it can see. The quality of the answer depends on both.

### Principles

1. **Start general, then get specific.** First say the goal, then list requirements.
2. **Break complex tasks into smaller steps.** Ask for the pieces one at a time rather than the whole feature at once. This is more reliable and easier to check.
3. **Be specific about requirements.** Say language, framework, version, naming rules and what *not* to do.
4. **Give examples** of input and output. One example is often worth a paragraph of description.
5. **State the output you want**: a code block, a table, a list of risks, a diff.
6. **Iterate.** If the first answer is off, say what is wrong and ask again. Rephrasing often helps.
7. **Follow good coding practices** yourself, because Copilot learns from the code in front of it. Clean, well-named code leads to better suggestions.

A common memory aid is the four **S**s: keep the prompt **single** (one task), **specific**, **short**, and **surround** it with the right context.

### A simple template

```text
Goal:        What I want done.
Context:     Where this code lives and anything Copilot must know.
Constraints: Language, framework, style, things to avoid.
Output:      How I want the answer (code, steps, table, diff).
```

### Before and after

| Weak prompt | Better prompt |
| --- | --- |
| `make this better` | `Refactor this method to reduce nesting and remove duplicated code. Keep the public signature. Do not change behaviour.` |
| `write tests` | `Write xUnit tests for CalculateInterest. Cover zero principal, negative rate and a normal case. Name tests Method_Scenario_ExpectedResult.` |
| `fix the bug` | `This method throws NullReferenceException when the list is empty. Explain the cause and suggest a fix with a test that reproduces it.` |
| `explain this` | `Explain this method to a new team member in five sentences. Mention any assumptions it makes about its inputs.` |

### Providing context

- **Select** the code you are asking about.
- **Attach** the relevant files, symbols, issues or pull requests (`#file`, `@` on github.com, the Add Context button).
- **Keep the chat on one topic.** Start a new chat for a new task. A long chat full of old files and earlier decisions dilutes the answer.
- **Put lasting context into instructions** (section 5) instead of retyping it.
- **Close irrelevant files**, and open the ones that matter, when you rely on inline suggestions.

### Habits that cause trouble

- Asking for a whole application in one prompt.
- Accepting the first answer without reading it.
- Pasting **secrets, credentials or customer data** into a prompt.
- Assuming Copilot knows about last week's change in a file it cannot see.
- Arguing with a wrong answer for many turns instead of starting a clean chat with a better prompt.

---

## 7. Responsible use

Using AI well means getting the benefit while keeping the controls you already rely on.

### You review everything

Treat Copilot's output like a pull request from a new colleague who works very fast and is sometimes wrong.

**Review checklist**

- Do I **understand** this code? If not, ask Copilot to explain it, or do not use it.
- Does it do what the **requirement** says, including edge cases and errors?
- Is it **secure**? Check input validation, authentication and authorisation, SQL and command construction, secrets, logging of sensitive data.
- Are the **libraries and APIs real, current and allowed** here? Models can invent function names or use outdated versions.
- Does it follow our **standards** and fit the existing design?
- Are there **tests**, and do they actually test the behaviour rather than repeat the code?
- Would I be comfortable defending this in an audit?

### Security considerations

- **Generated code can contain vulnerabilities**, because the model learns from code that contains them. Do not assume suggestions are secure.
- **Use your safety nets on all code, human or AI**: automated tests, code scanning, secret scanning and push protection, dependency review, and required code review. These are the same controls from Module 01 and later modules.
- **Do not put sensitive data in prompts.** Do not paste secrets, keys, personal data or confidential customer information. Prompts and context are sent to the service so Copilot can answer.
- **Be careful with agents.** An agent that can run commands and edit files can also make mistakes quickly. Give it the least access it needs, run it on a branch, and review the result. Approve tool and MCP connections deliberately.
- **Watch for prompt injection.** Text inside files, issues, web pages or tool results can contain instructions aimed at an AI. An agent should not be trusted to obey instructions it finds in content it reads.
- **Check licences.** Suggestions can occasionally resemble public code. The organization controls described below help manage that.

### Organization controls for Copilot

For Copilot Business and Copilot Enterprise, administrators have these controls.

| Control | What it does |
| --- | --- |
| **Seat management** | Decides who can use Copilot. |
| **Feature and model policies** | Switch features on or off for members, for example Chat, agent mode, the cloud agent, MCP servers, and which model providers are available. Organization owners choose the policy settings, and they apply to every member who gets access through the organization. |
| **Suggestions matching public code** | When blocked, Copilot checks a suggestion and about 150 characters of surrounding code against public code on GitHub, and does not show suggestions that match or nearly match. GitHub's IP indemnity commitment for Copilot depends on this setting being blocked, so check the current terms with your legal team. |
| **Content exclusion** | Tells Copilot to ignore chosen files, folders or repositories, for example files with confidential logic or sensitive configuration. Repository administrators, organization owners and enterprise owners can configure it. Excluded files get no inline suggestions, and their content is not used as context for suggestions or chat. Check the current documentation for which IDE modes honour it. At the time of writing, content exclusion is not supported in the edit and agent modes of Chat in some editors. |
| **Custom instructions at organization level** | Company-wide guidance on standards and security rules. |
| **Usage metrics and audit** | Show how Copilot is used and record changes to settings. |

**Plan for people, not only for tools.** Agree internal rules: what may be sent to Copilot, which tasks may use agents, who reviews AI-assisted changes, and how AI use is recorded. In banking and insurance, your model-risk, information-security and compliance teams may have requirements of their own. Check them before you start.

### Principles to keep

- **A person is accountable.** The author who commits the code owns it.
- **Review in proportion to the risk.** A test helper needs a light review. Authentication or payment logic needs an expert.
- **Prefer small, reviewable changes.**
- **Keep the controls on.** Branch protection, required reviews and required checks apply to AI-assisted pull requests too.
- **Be open about it.** If your team's policy requires you to say that AI helped, say so in the pull request.

---

## 8. Lab companion

This section helps you with the two labs. Your trainer will say which repository you use. The examples assume a small .NET web application, so adapt names to your sample repository.

### Lab 1: Use Copilot Chat to explain and improve code in the sample repository

**Goal:** use Chat to understand unfamiliar code, then improve it in a controlled way.

1. Open the sample repository in your IDE and open the Copilot Chat view.
2. **Orient yourself.** Ask in Ask mode:
   ```text
   Give me a short overview of this repository: what it does, how it is structured, and where the entry point is.
   ```
3. **Explain a file.** Open one source file, select a method or class, and run `/explain`. Then ask:
   ```text
   What assumptions does this code make about its inputs? What could go wrong?
   ```
4. **Find an improvement.** Ask for suggestions without changing anything:
   ```text
   List three concrete improvements to this code for readability, error handling or security. Do not change the code yet.
   ```
5. **Apply one improvement.** Choose one idea and ask for a small change:
   ```text
   Apply improvement 2 only. Keep the public signature. Explain what you changed.
   ```
6. **Generate a test.** Select the changed code and run `/tests`, then refine:
   ```text
   Rewrite the tests so they follow the pattern Method_Scenario_ExpectedResult and cover one error case.
   ```
7. **Review.** Read the diff in your IDE. Build and run the tests. Write down one thing Copilot got right and one thing you had to correct.

**Check yourself:** Can you explain the improved code to a colleague without Copilot's help?

### Lab 2: Add a repository custom instructions file and compare responses

**Goal:** see for yourself how instructions change what Copilot produces.

**Part A: baseline, with no instructions**

1. Make sure the repository has no `.github/copilot-instructions.md` yet.
2. Open a **new chat**. Ask these three prompts one after the other, and copy each answer into a notes file called `before.md`:
   ```text
   Write a method that saves a customer's account number.
   ```
   ```text
   Write a unit test for it.
   ```
   ```text
   How should I read the database connection string?
   ```

**Part B: add instructions**

3. Create `.github/copilot-instructions.md` with rules you can *see* in the output. Use the example in section 5 as a starting point and add two rules of your own, for example:
   - `Validate that account numbers are exactly 12 digits.`
   - `Never log account numbers. Log only the last four digits.`
4. Save the file and, if your IDE needs it, reload the window.

**Part C: compare**

5. Open a **new chat** (a new session is important, otherwise earlier answers influence the result). Ask the **same three prompts** and copy the answers into `after.md`.
6. Compare `before.md` and `after.md`:

   | Question | Before | After |
   | --- | --- | --- |
   | Did it validate the account number? | | |
   | Did it log sensitive data? | | |
   | Did the test follow the naming rule? | | |
   | Did it use configuration for the connection string? | | |

7. In Chat, open the **References** list for a response, if your IDE shows one. It tells you whether `copilot-instructions.md` was used.

**Things to notice**

- Instructions **improve consistency**, but they **do not guarantee** that Copilot follows every rule. Always review.
- Results vary between runs. If a rule is ignored, make it shorter and more specific.
- Contradictory rules give unpredictable results.

**Stretch:** add a path-specific instructions file with `applyTo: "**/*.cs"`, or a prompt file such as `security-review.prompt.md`, and run it from the chat box.

---

## 9. Reference: glossary, commands, self-check

### Glossary

| Term | Meaning |
| --- | --- |
| **Copilot** | GitHub's AI assistant for coding |
| **Inline suggestion** | Grey text in the editor that Copilot proposes as you type |
| **Next edit suggestion** | A prediction of the next change you will make, shown for you to accept |
| **Copilot Chat** | The conversational interface to Copilot |
| **Mode** | A way of working in Chat: Ask, Edit, Agent or Plan |
| **Slash command** | A shortcut such as `/explain` or `/tests` |
| **Chat variable** | A way to attach context to a prompt, such as `#file` or `#selection` |
| **Prompt** | The instruction you give Copilot |
| **Context** | Everything Copilot can see when it answers: your prompt, open files, selection, history and instructions |
| **Agent mode** | Chat mode in which Copilot works through several steps and can edit files and run commands |
| **Cloud agent** | Copilot working in the background on GitHub, producing a pull request. Earlier called the coding agent. |
| **MCP** | Model Context Protocol, an open standard for connecting agents to tools and data |
| **Custom instructions** | Markdown files with rules that Copilot reads automatically |
| **Prompt file** | A saved, reusable prompt you run on demand (`.prompt.md`) |
| **Custom agent** | A specialist Copilot profile defined in an `.agent.md` file |
| **Content exclusion** | A setting that tells Copilot to ignore chosen files or repositories |
| **Seat** | A Copilot licence assigned to one user |
| **Hallucination** | A confident answer that is wrong or invented |
| **Prompt injection** | Hidden instructions in content that try to steer an AI |

### Quick reference

| Task | What to do |
| --- | --- |
| Accept or dismiss an inline suggestion | `Tab` or `Esc` |
| Explain, fix, test or document selected code | `/explain`, `/fix`, `/tests`, `/doc` |
| Start a fresh conversation | `/clear` |
| Attach context | `#file`, `#selection`, `#codebase`, Add Context button |
| Repository-wide rules | `.github/copilot-instructions.md` |
| Rules for some files | `.github/instructions/NAME.instructions.md` with `applyTo` |
| Reusable task | `.github/prompts/NAME.prompt.md` |
| Specialist agent | `.github/agents/NAME.agent.md` |
| Let Copilot work on an issue | Assign the issue to Copilot |

### Self-check

Answer without looking, then check below.

1. Name the two Copilot plans designed for teams, and one difference between them.
2. What is the difference between an inline suggestion and Copilot Chat?
3. Which slash command generates unit tests for selected code?
4. How is agent mode different from Ask mode?
5. Describe what the cloud agent does when you assign it an issue.
6. After the cloud agent pushes to its pull request, why do workflows not run by themselves, and what must a person do?
7. What is the difference between custom instructions and a prompt file?
8. Where does the repository-wide instructions file live?
9. Give three techniques for writing a better prompt.
10. Name two reasons you must review Copilot's output, and two controls an organization can use.

**Answers**

1. **Copilot Business** and **Copilot Enterprise**. Business is for organizations (including those on GitHub Free or Team, or enterprises on Enterprise Cloud). Enterprise is for enterprises on GitHub Enterprise Cloud and includes everything in Business plus additional enterprise-grade capabilities.
2. An inline suggestion appears as you type and continues your code. Chat is a conversation in which you ask questions, request explanations, fixes and tests, and refine answers over several turns.
3. `/tests`.
4. Ask mode answers questions and shows suggestions without changing your files itself. Agent mode works through multiple steps on its own, edits several files and can run commands and tests.
5. It works in the background in a temporary environment, creates a branch (named `copilot/...`), commits changes, opens a draft pull request linked to the issue, and requests your review.
6. As a safety step, workflows do not run automatically for the agent's pushes. A person must click **Approve and run workflows** in the pull request.
7. Custom instructions are always applied to relevant requests. A prompt file is a saved task that runs only when you invoke it.
8. `.github/copilot-instructions.md`.
9. For example: start general then add specifics, break the task into smaller steps, give examples, state the output format, attach the right context, and iterate.
10. Reasons: Copilot can be confidently wrong, and it can produce insecure or unlicensed-looking code. Controls: blocking suggestions that match public code, content exclusion, feature and model policies, organization custom instructions, seat management, and the usual branch protection and required checks.

### Key takeaways

- Copilot ranges from suggestions as you type, to chat, to agents that carry out multi-step work. More autonomy means more need for review.
- Team plans (Business and Enterprise) add central management, policies and governance.
- Custom instructions, prompt files and custom agents let you teach Copilot your standards once.
- Good prompts are specific, small and well supplied with context. Start a new chat for a new task.
- You are accountable for what you commit. Review, test and scan AI-assisted code like any other.
- Keep sensitive data out of prompts, and use organization controls for public-code matching and content exclusion.

### Where to read more

- Copilot documentation home: <https://docs.github.com/en/copilot>
- Plans: <https://docs.github.com/en/copilot/get-started/plans>
- Best practices: <https://docs.github.com/en/copilot/get-started/best-practices>
- Prompt engineering for Copilot: <https://docs.github.com/en/copilot/concepts/prompting/prompt-engineering>
- Chat cheat sheet: <https://docs.github.com/en/copilot/reference/chat-cheat-sheet>
- Custom instructions: <https://docs.github.com/en/copilot/concepts/prompting-and-context/custom-instructions>
- Prompt files in VS Code: <https://code.visualstudio.com/docs/copilot/customization/prompt-files>
- Custom agents: <https://docs.github.com/en/copilot/concepts/agents/cloud-agent/about-custom-agents>
- Cloud agent overview: <https://docs.github.com/en/copilot/concepts/agents/cloud-agent/about-cloud-agent>
- Content exclusion: <https://docs.github.com/en/copilot/concepts/context/content-exclusion>
