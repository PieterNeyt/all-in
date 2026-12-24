#!/bin/bash
# all.sh <file for the numbers> <settings> : the six rooms, three at a time
cd "$(dirname "$0")"; o=$1; shift
for set in ${ROOMS:-"Arched,Library,BathHouse" "Chairs,Gallery,DiningHall"}; do for r in ${set//,/ }; do FAST=1 bash run.sh $r "$@" > $o.$r 2>&1 & done; wait; done; cat $o.* > $o; rm $o.*; echo ALL DONE >> $o
