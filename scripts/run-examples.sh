#!/usr/bin/env bash
# DotNetForge — run a level example
# Usage:
#   bash scripts/run-examples.sh --help
#   bash scripts/run-examples.sh --list
#   bash scripts/run-examples.sh --level 3 --example 04-good-queries-n-plus-1
#   bash scripts/run-examples.sh --level 1 --example 01-types-and-nullable
#
# NOTE: the examples are short code snippets, not runnable projects.
# A single .cs file runs with dotnet-script (install once:
# dotnet tool install -g dotnet-script). A snippet that has no '#r nuget'
# line needs no packages. A folder example runs with plain 'dotnet run'.
# Level 2 examples are the exception: they are Program.cs excerpts that
# only build inside a project created with `dotnet new web`, so this
# script refuses them — create the project and replace Program.cs instead.
#
# The script finds the example under the level's examples/ directory:
# a folder example runs with `dotnet run`, a single .cs file runs with
# dotnet-script, and a Level 2 example is refused (see the NOTE above).

set -e

ROOT="$(cd "$(dirname "$0")/.." && pwd)"

show_help() {
  cat <<'EOF'
DotNetForge example runner

Usage:
  run-examples.sh --level <1-6> --example <name>   Run one example
  run-examples.sh --list                           List all examples
  run-examples.sh --help                           Show this help

Options:
  --level <n>     Level number, 1 to 6 (6 is the Beyond the Roadmap appendix)
  --example <n>   Example name (without .cs), e.g. 04-good-queries-n-plus-1
  --list          List every example in every level
  --help          Show this help

Examples:
  bash scripts/run-examples.sh --level 3 --example 04-good-queries-n-plus-1
  bash scripts/run-examples.sh --level 1 --example 01-types-and-nullable
  bash scripts/run-examples.sh --list
EOF
}

list_examples() {
  echo "DotNetForge examples:"
  echo ""
  for level_dir in "$ROOT"/0*-*/; do
    [ -d "$level_dir" ] || continue
    level_name="$(basename "$level_dir")"
    echo "== $level_name =="
    if [ -d "$level_dir/examples" ]; then
      found=0
      for f in "$level_dir/examples"/*; do
        [ -e "$f" ] || continue
        echo "   - $(basename "$f")"
        found=1
      done
      [ "$found" -eq 0 ] && echo "   (no examples yet)"
    else
      echo "   (no examples folder yet)"
    fi
    echo ""
  done
}

LEVEL=""
EXAMPLE=""

while [ $# -gt 0 ]; do
  case "$1" in
    --help|-h)
      show_help
      exit 0
      ;;
    --list)
      list_examples
      exit 0
      ;;
    --level)
      if [ -z "${2:-}" ]; then
        echo "Error: --level needs a value (1 to 6)." >&2
        exit 1
      fi
      LEVEL="$2"
      shift 2
      ;;
    --example)
      if [ -z "${2:-}" ]; then
        echo "Error: --example needs a value. Try --list to see the names." >&2
        exit 1
      fi
      EXAMPLE="$2"
      shift 2
      ;;
    *)
      echo "Unknown option: $1" >&2
      show_help
      exit 1
      ;;
  esac
done

if [ -z "$LEVEL" ] || [ -z "$EXAMPLE" ]; then
  echo "Error: you must give --level and --example." >&2
  echo "Try: bash scripts/run-examples.sh --list" >&2
  exit 1
fi

case "$LEVEL" in
  1|2|3|4|5|6) ;;
  *)
    echo "Error: --level must be 1, 2, 3, 4, 5 or 6." >&2
    exit 1
    ;;
esac

LEVEL_DIR="$(find "$ROOT" -maxdepth 1 -type d -name "0$LEVEL-*" | head -n 1)"
if [ -z "$LEVEL_DIR" ]; then
  echo "Error: level $LEVEL folder not found under $ROOT." >&2
  exit 1
fi

# Level 2 examples are Program.cs excerpts, not standalone files: they only
# build inside a project created with `dotnet new web`, so neither
# `dotnet run` nor dotnet-script can run them from the examples folder.
if [ "$LEVEL" = "2" ]; then
  echo "Level 2 examples are Program.cs excerpts, not standalone files." >&2
  echo "Run one like this instead:" >&2
  echo "  dotnet new web -n MyExample" >&2
  echo "  cd MyExample" >&2
  echo "  # replace Program.cs with $LEVEL_DIR/examples/$EXAMPLE.cs, then:" >&2
  echo "  dotnet run" >&2
  exit 1
fi

# Examples are either a single .cs file or a small project folder.
TARGET_FILE="$LEVEL_DIR/examples/$EXAMPLE.cs"
TARGET_DIR="$LEVEL_DIR/examples/$EXAMPLE"

if [ -d "$TARGET_DIR" ]; then
  echo "Running example '$EXAMPLE' from level $LEVEL ..."
  echo "Folder: $TARGET_DIR"
  (cd "$TARGET_DIR" && dotnet run)
elif [ -f "$TARGET_FILE" ]; then
  echo "Running example '$EXAMPLE' from level $LEVEL ..."
  echo "File: $TARGET_FILE"
  # Single-file examples run with dotnet-script if installed,
  # otherwise we show the file and explain how to run it.
  if command -v dotnet-script >/dev/null 2>&1; then
    dotnet-script "$TARGET_FILE"
  else
    echo "" >&2
    echo "This example is a single .cs file." >&2
    echo "To run it, install dotnet-script once:" >&2
    echo "  dotnet tool install -g dotnet-script" >&2
    echo "Then run:" >&2
    echo "  dotnet-script \"$TARGET_FILE\"" >&2
    exit 1
  fi
else
  echo "Error: example '$EXAMPLE' not found in $LEVEL_DIR/examples/." >&2
  echo "Try: bash scripts/run-examples.sh --list" >&2
  exit 1
fi
