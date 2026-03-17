#!/bin/sh

set -eu

has_required_node() {
  if ! command -v node >/dev/null 2>&1; then
    return 1
  fi

  major="$(node -p "process.versions.node.split('.')[0]" 2>/dev/null || echo 0)"
  [ "${major:-0}" -ge 18 ]
}

if ! has_required_node; then
  for candidate_dir in "$HOME/.nvm/versions/node"/*/bin /opt/homebrew/bin /usr/local/bin; do
    if [ -x "$candidate_dir/node" ]; then
      major="$("$candidate_dir/node" -p "process.versions.node.split('.')[0]" 2>/dev/null || echo 0)"
      if [ "${major:-0}" -ge 18 ]; then
        PATH="$candidate_dir:$PATH"
        export PATH
        break
      fi
    fi
  done
fi

if ! has_required_node; then
  echo "Node.js >= 18 is required to run the web-app scripts." >&2
  exit 1
fi

exec "$@"
