using System.Collections.Generic;

namespace GPN600_001_Testtool.Modules
{
    /// <summary>
    /// Build-time module registry. Each module is guarded by a MODULE_* compilation symbol
    /// defined per edition in the .csproj (DefineConstants). A module excluded from an edition
    /// is not compiled in, so its type is physically absent from the shipped binary (unified
    /// plan §5). The registry only ever sees compiled-in modules. Tab order = registration order.
    /// </summary>
    public static class ModuleRegistry
    {
        public static IReadOnlyList<ITestModule> CreateModules(IModuleHost host)
        {
            var list = new List<ITestModule>();

            // --- Key injection first (flow runs top→bottom: inject keys, then auth, then tests) ---
#if MODULE_KMINJECTION
            list.Add(new KmInjection.KmInjectionModule());
#endif
#if MODULE_DUKPT
            list.Add(new DukptIpek.DukptIpekModule());
#endif
#if MODULE_DEVICEAUTH
            list.Add(new DeviceAuth.DeviceAuthModule());
#endif
#if MODULE_PINBLOCK
            list.Add(new PinBlockAes.PinBlockAesModule());
#endif
#if MODULE_OFFLINEPIN
            list.Add(new OfflinePin.OfflinePinModule());
#endif

            // --- Phase 4: spec-bound new module (ASL-NP-37625-01) ---
#if MODULE_PINOPS
            list.Add(new PinOps.PinOpsModule());
#endif

            // --- Phase 2: framed stubs (bytes/flow bound later) ---
            //#if MODULE_KTLOAD
            //            list.Add(new StubModule("KtLoad", "Kt Load (§3.1)", "ASL-NP-37625-03 §3.1 Load Temporary Key",
            //                "Load Temporary Key (Kt). Awaiting -03 §3.1 byte detail. RSA exchange shape: BindStart → ExchangeAuth → BindExecute → KeyTransport.",
            //                new[] { "BindStart", "ExchangeAuth", "BindExecute", "KeyTransport" }));
            //#endif
//2307 Update
#if MODULE_KTLOAD
            list.Add(new KtLoad.KtLoadModule());
#endif
            //#if MODULE_EMVL2
            //            list.Add(new StubModule("EmvL2", "EMV L2 (§8.17)", "ASL-NP-37625-01 §8.17 Contact EMV Level 2",
            //                "Full contact EMV Level-2 transaction driver. The OfflinePin module covers the offline-PIN slice; this module adds First/Second Action Analysis (CnD/CnE, §8.17.5/6) and Get EMV Tag Info (CnP, §8.17.10).",
            //                new[] { "StoreTerminalCFG (CnZ)", "StartPayment (CnA)", "ReadRecord (CnB)", "SetEMVConfig (CnC)", "FirstActionAnalysis (CnD)", "SecondActionAnalysis (CnE)", "GetTransactionInfo (CnQ)" }));
            //#endif
            //2307 Update
#if MODULE_EMVL2
            list.Add(new EmvL2.EmvL2Module());
#endif
            //#if MODULE_MAGIC
            //            list.Add(new StubModule("MagIc", "Mag / IC (§8.4/8.7/8.9)", "ASL-NP-37625-01 §8.4 §8.7 §8.9",
            //                "Magnetic-track read, swipe enable/disable, and IC card control (power, T=0/T=1, warm reset). Underpins EMV and encrypted-track flows.",
            //                new[] { "Mag-Track Read (§8.4)", "Enable/Disable Swipe (§8.7)", "ICC power on/off (§8.9)", "ICC T=0/T=1 communication (§8.9)" }));
            //#endif
            //2307 Update
#if MODULE_MAGIC
            list.Add(new MagIc.MagIcModule());
#endif
            //#if MODULE_EMVTAG
            //            list.Add(new StubModule("EmvTag", "EMV TAG Encrypt (§8.2)", "ASL-NP-37625-03 §8.2",
            //                "EMV TAG encryption test. Awaiting -03 §8.2 detail (Kwi loading + tag selection).",
            //                new[] { "Load Kwi", "Encrypt EMV TAG", "Verify host-side" }));
            //#endif
            //2307 Update
#if MODULE_EMVTAG
            list.Add(new EmvTagEncrypt.EmvTagEncryptModule());
#endif
            //#if MODULE_ONLINEPIN
            //            list.Add(new StubModule("OnlinePin", "Online PIN (§8.18)", "ASL-NP-37625-01 §8.18 (online)",
            //                "Online PIN block (DUKPT). Deferred per project scope; framed for completeness.",
            //                new[] { "Enter PIN (Cp0)", "Get PIN Block DUKPT (Cp2)", "Host DUKPT verify" }));
            //#endif
//2707 Update
#if MODULE_ONLINEPIN
            list.Add(new OnlinePin.OnlinePinModule());
#endif

            // --- Phase 5: encrypted-track / fuzzing (crypto/engine to be ported) ---
            // (DUKPT IPEK injection is now a real module registered at the top, under Master Key.)
            //#if MODULE_ENCTRACK
            //            list.Add(new StubModule("EncryptedTrack", "Encrypted Track (§11)", "ASL-NP-37625-03 §11.1/§11.2",
            //                "Encrypted magnetic / IC track data (DUKPT). Decrypt + verify host-side. Requires DukptCrypto port.",
            //                new[] { "Magnetic Data Notification (Cn5, §8.17.9)", "DUKPT decrypt track", "Verify ISO9564 fmt-0 PIN block" }));
            //#endif
//2307 Update
#if MODULE_ENCTRACK
            list.Add(new EncryptedTrack.EncryptedTrackModule());
#endif
            //#if MODULE_FUZZING
            //            list.Add(new StubModule("Fuzzing", "Fuzzing (§3)", "ASL-NP-37625-01 §3 logical level",
            //                "Logical-level fuzzing: mutate frame LEN, R-ID, mid-message DLE/EOT, undefined cm/pm (expect error 01). Built on the §3 frame contract + §7/§9 error catalog. Fuzzing engine to be ported from MPT200FuzzingTool.",
            //                new[] { "LEN field mutation", "R-ID toggle", "DLE/EOT injection", "Undefined cm/pm sweep" }));
            //#endif
//2707 Update
#if MODULE_FUZZING
            list.Add(new Fuzzing.FuzzingModule());
#endif

            // --- Internal-only diagnostic ---
#if MODULE_RAWCOMMAND
            list.Add(new RawCommand.RawCommandModule());
#endif

            return list;
        }
    }
}
