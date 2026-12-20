#!/usr/bin/env bash
# Ein Agent pro Git Worktree. Nutzung:
#   scripts/worktree.sh new <name>      legt ../Gatewright-wt/<name> auf Branch agent/<name> an
#   scripts/worktree.sh list
#   scripts/worktree.sh remove <name>   entfernt den Worktree (Branch bleibt, bis er gemergt ist)
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
base="$(dirname "$root")/Gatewright-wt"
cmd="${1:-}"; name="${2:-}"
case "$cmd" in
  new)
    [ -n "$name" ] || { echo "Name fehlt"; exit 1; }
    mkdir -p "$base"
    git -C "$root" worktree add -b "agent/$name" "$base/$name" main
    echo "Fertig: $base/$name (Branch agent/$name)" ;;
  list) git -C "$root" worktree list ;;
  remove)
    [ -n "$name" ] || { echo "Name fehlt"; exit 1; }
    git -C "$root" worktree remove "$base/$name" ;;
  *) echo "Nutzung: new <name> | list | remove <name>"; exit 1 ;;
esac
