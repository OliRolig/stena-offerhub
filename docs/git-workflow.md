# Git workflow

We are two developers working in one repository. We use a lightweight **GitHub Flow**:
`main` is always working, and all changes go through short-lived feature branches and pull requests.

## Rules

1. `main` must always build and pass all tests. Nobody pushes directly to `main`.
2. Every task starts from a Jira issue (project key `OH`) and gets its own branch.
3. Changes are merged through a pull request that the other developer reviews and approves.
4. Branches are short-lived (ideally 1-3 days) and deleted after merge.

## Branch naming

```
<type>/OH-<issue-number>-<short-description>
```

| Type | Use for | Example |
|---|---|---|
| `feature/` | New functionality | `feature/OH-12-price-list-repository` |
| `fix/` | Bug fixes | `fix/OH-31-bv2-rounding` |
| `docs/` | Documentation only | `docs/OH-40-domain-model-diagram` |
| `chore/` | Setup, tooling, dependencies | `chore/OH-2-ci-pipeline` |

Including the Jira key links the branch to the issue in Jira.

## Commit messages (Conventional Commits)

```
<type>(<optional scope>): <short summary in imperative mood>
```

| Type | Meaning |
|---|---|
| `feat` | New functionality |
| `fix` | Bug fix |
| `docs` | Documentation |
| `test` | Adding or changing tests |
| `refactor` | Code change without changed behaviour |
| `chore` | Build, tooling, configuration |

Examples:

```
feat(domain): add BV1 calculation
fix(web): show prices with two decimals
test(application): cover quotation without transport
docs: add domain model diagram
```

Add the Jira key in the body or footer when relevant, e.g. `Refs: OH-12`.

## Daily flow

```bash
git switch main
git pull                                    # get the latest main
git switch -c feature/OH-12-price-list-repository
# ... work, small commits ...
dotnet build; dotnet test                   # must pass before pushing
git push -u origin feature/OH-12-price-list-repository
# open a pull request on GitHub, ask your partner for review
```

After the PR is approved and merged (squash or merge commit), delete the branch and update local `main`:

```bash
git switch main
git pull
git branch -d feature/OH-12-price-list-repository
```

If `main` moved while you were working, update your branch before the PR is merged:

```bash
git fetch
git rebase origin/main      # or: git merge origin/main
```

## Pull request checklist

- [ ] Branch name and PR title reference the Jira issue
- [ ] `dotnet build` and `dotnet test` pass
- [ ] Architecture rules in `CLAUDE.md` respected (e.g. Domain does not reference Infrastructure)
- [ ] No Stena workbooks or customer quotations committed
- [ ] Reviewed and approved by the other developer

## Branching strategy

```mermaid
gitGraph
    commit id: "chore: initial setup"
    branch feature/OH-12-price-list-repository
    checkout feature/OH-12-price-list-repository
    commit id: "feat: add IPriceListRepository"
    commit id: "feat: add in-memory implementation"
    checkout main
    branch feature/OH-15-bv-calculation
    checkout feature/OH-15-bv-calculation
    commit id: "feat: add BV1 calculation"
    checkout main
    merge feature/OH-12-price-list-repository id: "PR #1 reviewed"
    checkout feature/OH-15-bv-calculation
    merge main id: "sync with main"
    commit id: "test: cover BV2 and BV3"
    checkout main
    merge feature/OH-15-bv-calculation id: "PR #2 reviewed"
    branch fix/OH-31-bv2-rounding
    checkout fix/OH-31-bv2-rounding
    commit id: "fix: round BV2 to two decimals"
    checkout main
    merge fix/OH-31-bv2-rounding id: "PR #3 reviewed"
```
