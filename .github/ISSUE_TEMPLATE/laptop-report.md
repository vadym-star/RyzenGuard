---
name: Laptop report
about: Tell us how RyzenGuard works on your laptop (works, partly works, or not at all)
title: "[Laptop] <brand and model>"
labels: hardware
---

**Laptop model:** (for example Lenovo Legion 5 15ACH6H)
**CPU / GPU:** (for example Ryzen 7 5800H / RTX 3060 Laptop)
**Windows version:**
**RyzenGuard version:**

### Hardware check

Run this once from an admin terminal in the RyzenGuard folder. It only reads, nothing is changed:

```
RyzenGuard.exe --probe
```

Then open the newest file in the `logs` folder and paste the lines here:

```
(paste the log lines)
```

### What works

- [ ] CPU limits are applied and restored after a reset
- [ ] Performance modes
- [ ] Fan speeds are shown
- [ ] Fans at maximum
- [ ] GPU stats
- [ ] Battery charge modes / limit

### What does not work or looks wrong

