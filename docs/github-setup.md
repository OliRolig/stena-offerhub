# GitHub setup

One-time setup of the GitHub repository. Done by the repository owner.

## 1. Create the private repository

> The repository **must be private**. It will contain the architecture and code for a Stena solution.

With the GitHub CLI:

```bash
gh auth login                                   # once per machine
gh repo create stena-offerhub --private --source . --remote origin --push
```

Or on github.com: **New repository** → name `stena-offerhub` → **Private** → do *not* add a README,
.gitignore or license (they already exist) → then:

```bash
git remote add origin https://github.com/<owner>/stena-offerhub.git
git push -u origin main
```

## 2. Invite your partner

**Settings → Collaborators → Add people** → enter their GitHub username. They accept the invitation
by email or at github.com/notifications. With the CLI:

```bash
gh api -X PUT repos/<owner>/stena-offerhub/collaborators/<partner-username> -f permission=push
```

## 3. Protect `main`

Branch protection and rulesets on **private** repositories require GitHub Pro (or Team).
As students you can get Pro for free via the
[GitHub Student Developer Pack](https://education.github.com/pack). Without it, agree to never
push to `main` directly (VS Code already warns you, see `.vscode/settings.json`).

**Settings → Rules → Rulesets → New branch ruleset**:

- Name: `protect-main`, Enforcement: **Active**
- Target branches: **Include default branch**
- Enable:
  - **Restrict deletions**
  - **Block force pushes**
  - **Require a pull request before merging** → required approvals: **1**
  - **Require status checks to pass** → add `build-and-test` (appears after the CI workflow has run once)

## 4. Recommended repository settings

**Settings → General → Pull Requests**:

- Allow squash merging (default message: pull request title)
- **Automatically delete head branches**

## 5. Partner: clone the repository

```bash
git clone https://github.com/<owner>/stena-offerhub.git
cd stena-offerhub
code .
```

Install the recommended extensions when VS Code asks.

## 6. Jira (optional)

Install the **GitHub for Jira** app in Jira and connect the repository. Branches, commits and PRs that
contain an issue key such as `OH-12` then show up on the Jira issue.
