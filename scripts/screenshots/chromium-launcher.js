'use strict';

// The single JavaScript entry point for starting Chromium (issue #287). Centralizing the launch
// arguments here, instead of requiring 'playwright' at each call site, avoids starting a
// user-profile-backed Chromium without the switch that keeps Windows from writing jumplist
// artifacts (%AppData%\Microsoft\Windows\Recent\CustomDestinations) for the started process.
// Equal to the argument list in Rezepte.Tests.Browser/Infrastructure/ChromiumLauncher.cs,
// enforced by ChromiumLaunchGuardTests.
//
// Evidence for --test-type: in Chromium's source, JumpListUpdater::IsEnabled()
// (chrome/browser/win/jumplist_updater.cc) returns false whenever switches::kTestType is set,
// for both Chromium revisions this repository's Playwright packages install (1255 for
// Microsoft.Playwright 1.65.2, 1234 for this npm package, playwright 1.62.0).
//
// --disable-custom-jumplist, the switch originally proposed for issue #287, was rejected: it
// does not occur anywhere in either revision's Chromium or headless-shell binary, so it has no
// effect on the builds actually in use (confirmed by a binary string search; see
// Docs/testing.md for the verification result).
const { chromium } = require('playwright');

const ARGS = ['--test-type'];

async function launchChromium() {
  return chromium.launch({ headless: true, args: ARGS });
}

module.exports = { launchChromium };
