#! /opt/homebrew/bin/gforth
require ./bignum.fs

\ Seeded pseudo-random bignums.  One 31-bit LCG, so runs are
\ reproducible from rnd-seed!; all results are fresh blocks the caller
\ frees.

variable rnd-seed

: rnd-seed! ( u -- ) rnd-seed ! ;
: rnd-seed@ ( -- u ) rnd-seed @ ;

: rnd-cell ( -- u )
  rnd-seed @ 1103515245 * 12345 + $7FFFFFFF and dup rnd-seed ! ;

\ r in [0, limit), limit > 0
: bn-random-below ( limit -- r )
  { limit } 0 0 { t r }
  limit @ bn-alloc to t
  limit @ 0 ?do
    rnd-cell bn-radix mod t i bn-limb!
  loop
  limit @ t bn-len!
  t bn-trim
  t limit bn-mod to r
  t bn-free
  r ;

\ r in [1, limit-1), limit > 1
: bn-random ( limit -- r )
  { limit } 0 { r }
  limit bn-random-below to r
  r bn-len@ 0= if
    r bn-free
    1 bn-alloc to r
    1 r bn-set-u
  then
  r ;
