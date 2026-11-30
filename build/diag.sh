#!/usr/bin/env bash
# Builds the given project/solution and prints unique diagnostics (agent helper).
export DOTNET_CLI_TELEMETRY_OPTOUT=1 TESTINGPLATFORM_TELEMETRY_OPTOUT=1
dotnet build "$@" -v q -nologo 2>&1 | grep -E "warning|error" | sed -E 's/ \[[^]]*\]$//; s/\(https[^)]*\)//; s#^.*StartAsAdmin[\/]src[\/]##; s#^.*StartAsAdmin[\/]tests[\/]##' | sort -u
