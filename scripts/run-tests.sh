#!/bin/sh
# Runs the unit tests, then a functional suite: Quick, Sanity or Regression.
set -eu

suite="${1:-Quick}"
cd "$(git rev-parse --show-toplevel)"

if [ -f src/LeadCrm.sln ]; then
  unit=src/tests/LeadCrm.UnitTests/LeadCrm.UnitTests.csproj
  functional=src/tests/LeadCrm.FunctionalTests/LeadCrm.FunctionalTests.csproj
else
  unit=UnitTestCases/LeadCrm.UnitTests.csproj
  functional=FunctionalTestCases/LeadCrm.Tests.csproj
fi

echo "Running unit tests..."
dotnet test "$unit" --nologo --logger 'console;verbosity=minimal'

echo "Running $suite functional tests..."
dotnet test "$functional" --nologo -p:TestSuite="$suite" --logger 'console;verbosity=minimal'
