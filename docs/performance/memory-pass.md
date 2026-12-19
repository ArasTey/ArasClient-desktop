# Desktop memory / motion pass
The isolated baseline is the previously released customized commit 63d64e6.
Normal rendering configuration is unchanged. The optional Linux X11 setting
`ARAS_X11_DIRECT_SOFTWARE=1` selects Skia CPU drawing instead of software
OpenGL when a GPU is not in use; it is not a memory recommendation for a
hardware-accelerated desktop. See native comparison evidence and limits.
No periodic forced GC, working-set trimming, lower render resolution or
animation frame caps are used. The native real-time collectors own the current
core session and aren't started when disconnected.
