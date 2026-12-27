'use strict';

// The single JavaScript entry point for starting Chromium (issue #287). Centralizing the launch
// arguments here, instead of requiring 'playwright' at each call site, avoids starting a
// user-profile-backed Chromium without the switch that keeps Windows from writing jumplist
// artifacts (%AppData%\Microsoft\Windows\Recent\CustomDestinations) for the started process.
// Equal to the argument list in Rezepte.Tests.Browser/Infrastructure/ChromiumLauncher.cs,
// enforced by ChromiumLaunchGuardTests.
const { chromium } = require('playwright');

const ARGS = ['--test-type'];

async function launchChromium(options = {}) {
  return chromium.launch({ ...options, headless: true, args: ARGS });
}

module.exports = { launchChromium, ARGS };
