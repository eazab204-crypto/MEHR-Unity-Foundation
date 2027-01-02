using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

namespace MEHR.Foundation.Editor
{
    /// <summary>
    /// W1 evidence: the Addressables content build actually runs in the editor session, so a group
    /// that cannot pack fails here rather than on a headset. The bundles are build output: they are
    /// gitignored and never committed, and the report states where they landed.
    /// </summary>
    public static class AddressablesContentBuild
    {
        private const string StepName = "Addressables content build";

        public static StepResult Run()
        {
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                return new StepResult(StepName, Status.Fail,
                    "no Addressables settings exist; the configuration step did not run or did not persist.");
            }

            int entries = 0;
            int groups = 0;
            for (int i = 0; i < settings.groups.Count; i++)
            {
                AddressableAssetGroup group = settings.groups[i];
                if (group == null)
                {
                    continue;
                }

                groups++;
                if (group.entries != null)
                {
                    entries += group.entries.Count;
                }
            }

            // BuildPlayerContent is void: success is the absence of an exception plus the content it
            // actually produced. An empty library legitimately packs nothing, so a zero bundle count
            // is only a failure when there was something to pack.
            AddressablesPlayerBuildResult result = null;
            try
            {
                AddressableAssetSettings.BuildPlayerContent(out result);
            }
            catch (Exception exception)
            {
                return new StepResult(StepName, Status.Fail,
                    "BuildPlayerContent threw " + exception.GetType().Name + ": " + exception.Message);
            }

            int bundles = 0;
            if (result != null && result.AssetBundleBuildResults != null)
            {
                bundles = result.AssetBundleBuildResults.Count;
            }

            long bytes = BundleBytes();
            bool ok = entries == 0 || bundles > 0 || bytes > 0;

            StringBuilder detail = new StringBuilder();
            detail.Append("result=").Append(ok ? "Succeeded" : "Failed")
                .Append("; groups=").Append(groups.ToString(CultureInfo.InvariantCulture))
                .Append("; addressable entries=").Append(entries.ToString(CultureInfo.InvariantCulture))
                .Append("; bundles=").Append(bundles.ToString(CultureInfo.InvariantCulture))
                .Append("; bundle bytes on disk=").Append(bytes.ToString("N0", CultureInfo.InvariantCulture))
                .Append("; output=Assets/StreamingAssets/aa (gitignored, never committed)");

            if (entries == 0)
            {
                detail.Append("; the library is empty, so the build packs no content: this row proves the "
                              + "build pipeline runs, not that any anatomy is addressable yet");
            }

            return new StepResult(StepName, ok ? Status.Pass : Status.Fail, detail.ToString());
        }

        private static long BundleBytes()
        {
            string root = Path.Combine("Assets", "StreamingAssets", "aa");
            if (!Directory.Exists(root))
            {
                return 0;
            }

            long total = 0;
            string[] files = Directory.GetFiles(root, "*", SearchOption.AllDirectories);
            for (int i = 0; i < files.Length; i++)
            {
                total += new FileInfo(files[i]).Length;
            }

            return total;
        }
    }
}
