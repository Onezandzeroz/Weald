Hearth benchmarks
  date        2026-12-31
  runtime     .NET 10.0.16
  os          Microsoft Windows 10.0.26100 (X64)
  cpu         Intel64 Family 6 Model 165 Stepping 2, GenuineIntel
  cores       16 logical
  build       release, no debugger
  gc          workstation, server=False

  tick, idle world (60 Hz budget 16.67 ms)                 114.23 ns median       385.24 ns p95   (60,000 per batch)
  evaluations per idle tick (0 expected)                    0.000 count
  signal chain of 50, one root change                        4.46 us median         5.18 us p95   (50,000 per batch)
  evaluations per chain change (root + 50 nodes, 51 expected)     51.000 count
  fan-out to 1,000 leaves, one root change                 111.57 us median       114.17 us p95   (5,000 per batch)
  evaluations per fan-out change (root + 1,000 leaves, 1,001 expected)   1001.000 count
  render packet build, 2003 draws                            4.80 ms median         5.06 ms p95   (200 per batch)
  chronicle append                                         644.02 ns median      1081.48 ns p95   (1,000,000 per batch)
  canonical hash, 2005 entities                             13.84 ms median        17.58 ms p95   (200 per batch)
  World.Commit, one field through the front door             2.19 us median         2.49 us p95   (100,000 per batch)
  replication event encode+decode                          104.59 ns median       116.54 ns p95   (1,000,000 per batch)
  Kindling parse+print, Door vector                         20.63 us median        22.50 us p95   (20,000 per batch)
  compile the Door Ember from Kindling, cold               129.60 us median       134.90 us p95   (1 per batch)
  attach a Door Ember to a new entity                        2.58 ms median         4.62 ms p95   (100 per batch)
  one Door opening then closing, 80 ticks                  271.40 us median       390.20 us p95   (1 per batch)
  evaluations per tick while one Door eases                 3.652 count
  us per tick while one Door eases                          3.393 count
  tick, 2,400 idle Doors attached                           73.28 ns median       121.22 ns p95   (20,000 per batch)
  evaluations per idle tick, Doors attached (0 expected)      0.000 count

Numbers are from this machine only. No charter target is claimed met by them.

Run on the development laptop on 2026-12-31, which measured about 45 percent slower
across the rows this date did not touch (the chain, the fan-out, the packet build, the hash)
than on 2026-12-29. Compare rows within one run. The Door rows are new: a cold compile, an
attach, a tick while one Door eases (3.65 evaluations: its smooth node, two signals and the
drive), and a tick with 2,400 idle Doors attached, which costs what a tick with none does.
The attach is dominated by the graph deriving its evaluation order again over every attached
node; incremental ordering is work for the entity-model slice.
