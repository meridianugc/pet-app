#!/bin/bash
cd /root/rh
run() { ~/bvenv/bin/python people.py -- $1 /tmp/rh_$1.blend export > /tmp/log_$1.txt 2>&1; echo "$1 $(grep -c Traceback /tmp/log_$1.txt) $(grep EXPORT /tmp/log_$1.txt | cut -c1-60)"; }
export -f run
printf "%s\n" Casual2_Female Casual2_Male Casual3_Female Casual3_Male Casual_Male Suit_Female Suit_Male OldClassy_Female Worker_Female Casual_Bald Chef_Female Doctor_Female_Young | xargs -P 3 -I{} bash -c 'run {}'
