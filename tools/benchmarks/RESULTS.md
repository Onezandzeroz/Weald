Hearth benchmarks
  date        2026-12-29
  runtime     .NET 10.0.16
  os          Microsoft Windows 10.0.26100 (X64)
  cpu         Intel64 Family 6 Model 165 Stepping 2, GenuineIntel
  cores       16 logical
  build       release, no debugger
  gc          workstation, server=False

  tick, idle world (60 Hz budget 16.67 ms)                  75.59 ns median       344.31 ns p95   (60,000 per batch)
  evaluations per idle tick (0 expected)                    0.000 count
  signal chain of 50, one root change                        3.01 us median         3.11 us p95   (50,000 per batch)
  evaluations per chain change (root + 50 nodes, 51 expected)     51.000 count
  fan-out to 1,000 leaves, one root change                  70.24 us median        81.89 us p95   (5,000 per batch)
  evaluations per fan-out change (root + 1,000 leaves, 1,001 expected)   1001.000 count
  render packet build, 2003 draws                            3.31 ms median         3.39 ms p95   (200 per batch)
  chronicle append                                         498.89 ns median       955.72 ns p95   (1,000,000 per batch)
  canonical hash, 2005 entities                              9.46 ms median        12.56 ms p95   (200 per batch)
  World.Commit, one field through the front door             2.26 us median         2.51 us p95   (100,000 per batch)
  replication event encode+decode                           94.99 ns median        96.90 ns p95   (1,000,000 per batch)
  Kindling parse+print, Door vector                         20.67 us median        21.47 us p95   (20,000 per batch)

Numbers are from this machine only. No charter target is claimed met by them.
