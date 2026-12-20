#!/usr/bin/env bash
# Gate 1: alle Simulationstests. Exit Code 0 nur wenn alles gruen ist.
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet run -c Release --project sim-core/tests/Gatewright.Core.Tests
