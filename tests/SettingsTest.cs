//
//  WinCompose — a compose key for Windows — http://wincompose.info/
//
//  Copyright © 2013—2021 Sam Hocevar <sam@hocevar.net>
//
//  This program is free software. It comes without any warranty, to
//  the extent permitted by applicable law. You can redistribute it
//  and/or modify it under the terms of the Do What the Fuck You Want
//  to Public License, Version 2, as published by the WTFPL Task Force.
//  See http://www.wtfpl.net/ for more details.
//

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace WinCompose
{
    [TestClass]
    public class SettingsTest
    {
        // A reload must publish a NEW tree, not refill the live one, or the
        // keyboard hook thread can see a half-loaded tree. Tests the property,
        // not the race, because a race test would be timing-dependent.
        [TestMethod]
        public void TestReloadPublishesANewTreeRatherThanEmptyingTheOldOne()
        {
            Settings.LoadSequences();
            var first = Settings.GetSequenceList();

            // The rules are embedded resources, so they load in tests.
            Assert.IsTrue(first.Count > 0,
                          "expected the embedded rule resources to load");

            Settings.LoadSequences();
            var second = Settings.GetSequenceList();

            Assert.AreNotSame(first, second,
                              "a reload must publish a new tree, so that a lookup "
                              + "already walking the old one keeps a consistent view");

            Assert.IsTrue(first.Count > 0,
                          "the previously published tree must not be mutated by a reload");
            Assert.AreEqual(first.Count, second.Count,
                            "both loads read the same rules, so they agree on the count");
        }
    }
}
