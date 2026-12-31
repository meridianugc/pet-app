#!/bin/bash
# Gives the build its own copy of Unity's render pipeline, taken from the editor itself, and changes it (farshadows.py).
# Unity uses a package that lies in Packages/ instead of its own. The copy is made at every build and never kept in here:
# the code is Unity's, and this repository is open to everyone. If anything goes wrong the game is built with Unity's own.
IMAGE=$1; PROJECT=$2; NAME=com.unity.render-pipelines.universal; HERE=$(cd "$(dirname "$0")" && pwd)
docker run --rm "$IMAGE" tar -cf - -C /opt/unity/Editor/Data/Resources/PackageManager/BuiltInPackages "$NAME" | tar -xf - -C "$PROJECT/Packages" \
  && python3 "$HERE/farshadows.py" "$PROJECT/Packages/$NAME" && exit 0
echo "::warning::No own copy of the render pipeline: the far shadows are drawn every picture"
rm -rf "${PROJECT:?}/Packages/$NAME"
