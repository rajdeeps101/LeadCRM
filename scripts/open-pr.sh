#!/bin/sh
# Pushes the current branch (the pre-push hook runs the tests) and opens a pull request into main.
set -eu

cd "$(git rev-parse --show-toplevel)"
git config core.hooksPath .githooks

branch="$(git branch --show-current)"
if [ -z "$branch" ] || [ "$branch" = main ]; then
  echo "Switch to a feature branch first." >&2
  exit 1
fi

if [ -n "$(git status --porcelain)" ]; then
  echo "Commit or stash your changes first, so the tests run on exactly what is pushed." >&2
  exit 1
fi

git push -u origin HEAD

url="$(gh pr list --head "$branch" --base main --state open --json url --jq '.[0].url // empty')"
if [ -n "$url" ]; then
  echo "Pull request already open and updated: $url"
else
  gh pr create --base main --head "$branch" --fill
fi
