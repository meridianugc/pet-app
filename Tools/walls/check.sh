#!/bin/bash
# Nothing invisible may stop the player: every TestFlight needs the wall scans (Linux tours "wallscan",
# "wallscanrooms", "wallscanrooms2", "wallscanitaly", "wallscansweden", "wallscannorrland", "wallscanwest" and "wallscanwest1" to "9", one per part of the West, see TownWallScan.cs) to have passed on this branch.
# Fails if a scan is missing or found something. Says so, without failing, if scripts changed after a scan.
cd "$(git rev-parse --show-toplevel)" || exit 1
bad=0; scripts=Unity/PocketPetWorld/Assets/PocketPet/Scripts
for f in wallscan/wallscan-report.txt wallscanrooms/taps-report.txt wallscanrooms2/taps-report.txt wallscan{italy,florence,milan,naples,vesuvius,modena,sweden,gothenburg,malmo,copenhagen,norrland,paris,riviera,chamonix,london,edinburgh,inverness,dublin,tokyo,hakone,amsterdam,brussels,bruges,antwerp,berlin,hamburg,munich,garmisch,zurich,zermatt,vienna,salzburg,prague,budapest,warsaw,krakow,newyork,dubai,barcelona,madrid,seville,ibiza,lisbon,porto,oslo,bergen,helsinki,reykjavik,athens,santorini,dubrovnik,belgrade,bucharest,istanbul,sydney,bangkok,cancun,vegas,rio,kyiv,moscow,minsk,sanmarino,andorra,nicosia,valletta,chisinau,sofia,pristina,skopje,tirana,podgorica,sarajevo,zagreb,ljubljana,bratislava,vaduz,bern,luxembourg,vilnius,riga,tallinn,west,west1,west2,west3,west4,west5,west6,west7,west8,west9}/wallscan-report.txt; do
  p=docs/screens/tours/$f; t=${f%%/*}; report=$(git show "HEAD:$p" 2>/dev/null)
  if [ -z "$report" ]; then echo "::error::$t: no report on this branch, run the tour"; bad=1; continue; fi
  if grep -q '^ALL PASS' <<< "$report"; then echo "$t: passed"; else
    echo "::error::$t: found something invisible that stops you"; grep '^FAIL' <<< "$report" | cut -c1-300; bad=1; fi
  at=$(git log -1 --format=%H -- "$p"); n=$(git log --oneline "$at..HEAD" -- "$scripts" | wc -l)
  [ "$n" -gt 0 ] && echo "::warning::$t: $n commits changed scripts since this scan"
done
exit $bad
