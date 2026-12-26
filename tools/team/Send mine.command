#!/bin/sh
# Double-click me (tools/team/README.md).
cd "$(dirname "$0")/../.." || exit 1
python3 -I tools/team/team.py send
printf "\nYou can close this window."
read -r _
