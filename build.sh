#!/usr/bin/env bash
#
# Builds, tests and packs Anywhere.ArcGIS using the dotnet CLI.
#
set -euo pipefail

configuration="Release"
version=""
version_suffix=""
skip_tests=false
skip_format=false
skip_pack=false

usage() {
  cat <<'EOF'
Usage: ./build.sh [options]

Options:
  -c, --configuration <Debug|Release>  Build configuration (default: Release)
      --version <version>              Override the package version (default: project file)
      --version-suffix <suffix>        SemVer pre-release suffix, e.g. beta.1
      --skip-tests                     Skip running the unit tests
      --skip-format                    Skip the dotnet format verification step
      --skip-pack                      Skip creating the NuGet package
  -h, --help                           Show this help
EOF
}

while [[ $# -gt 0 ]]; do
  case "$1" in
    -c|--configuration) configuration="${2:?missing value for $1}"; shift 2 ;;
    --version) version="${2:?missing value for $1}"; shift 2 ;;
    --version-suffix) version_suffix="${2:?missing value for $1}"; shift 2 ;;
    --skip-tests) skip_tests=true; shift ;;
    --skip-format) skip_format=true; shift ;;
    --skip-pack) skip_pack=true; shift ;;
    -h|--help) usage; exit 0 ;;
    *) echo "Unknown option: $1" >&2; usage >&2; exit 1 ;;
  esac
done

root="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
solution="$root/Anywhere.ArcGIS.sln"
test_project="$root/tests/Anywhere.ArcGIS.Test/Anywhere.ArcGIS.Test.csproj"
library_project="$root/src/Anywhere.ArcGIS/Anywhere.ArcGIS.csproj"
artifacts="$root/artifacts"

version_props=()
if [[ -n "$version" ]]; then
  if [[ -n "$version_suffix" ]]; then
    full_version="$version-$version_suffix"
  else
    full_version="$version"
  fi
  version_props=("-p:Version=$full_version")
fi

run() {
  echo "> dotnet $*"
  dotnet "$@"
}

run restore "$solution"
run build "$solution" -c "$configuration" --no-restore --nologo ${version_props[@]+"${version_props[@]}"}

if [[ "$skip_format" == false ]]; then
  run format "$solution" --verify-no-changes --no-restore --verbosity minimal
fi

if [[ "$skip_tests" == false ]]; then
  run test --project "$test_project" -c "$configuration" --no-build --nologo ${version_props[@]+"${version_props[@]}"}
fi

if [[ "$skip_pack" == false ]]; then
  mkdir -p "$artifacts"
  run pack "$library_project" -c "$configuration" --no-build --nologo -o "$artifacts" ${version_props[@]+"${version_props[@]}"}
fi
