# GSD Workflow

GSD is the planning and execution tool used in this repository. This doc describes only the tool. The repository's
own rules live in the docs linked at the end, and GSD's settings only implement them.

## Setup

GSD core is committed under `.claude/` for Claude Code and `.codex/` for Codex, so a clone already has it. It runs
on Node; [tools/node-setup](../../tools/node-setup/README.md) explains the one step after cloning and how to update
GSD.

## Starting work

File-changing work can start through a GSD command, so the planning files and the execution context stay in sync:

- `/gsd-new-project` once, to create the project, requirements and roadmap files;
- `/gsd-fast` for a trivial task done inline, with no plan file;
- `/gsd-quick` for a small fix, a doc update or another ad-hoc task; its task id has the form the git workflow sets
  for work outside a plan;
- `/gsd-debug` for investigation and bug fixing;
- `/gsd-plan-phase` and `/gsd-execute-phase` for planned phase work;
- `/gsd-progress` or `/gsd-help` to see the current position and every command.

## Where GSD keeps its files

GSD keeps its planning files under `.planning/`: the project, requirements, roadmap and state files, one folder per
phase under `.planning/phases/` with its context, plans and summaries, and research under `.planning/research/`. Its
settings are in `.planning/config.json`. The folder appears with the first GSD command that needs it.

This file is written by hand. GSD's `generate-claude-md` command is not used in this repository: without a
`claude_md_path` setting in `.planning/config.json` it writes a new `.claude/CLAUDE.md`, which is not part of the
docs tree.

## Repository rules GSD follows

- [Git workflow](git-workflow.md): branches, commits, pull requests and versions.
- [Verification](verification.md): the checks to run before a pull request.
- [Documentation](documentation.md): how docs are written and linked.
- [Agent guide](../../AGENTS.md): the hard rules and the index of every other doc.
