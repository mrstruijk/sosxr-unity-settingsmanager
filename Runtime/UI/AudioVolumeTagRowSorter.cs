using System.Collections.Generic;
using UnityEngine;


namespace SOSXR.SettingsManager.UI
{
    /// <summary>
    ///     Orders the <see cref="AudioVolumeTagRow" />s under this transform so each group's members come right after the
    ///     group, from the tags' <see cref="AudioVolumeTag.Group" />. Rows only swap places among the slots rows already
    ///     take; other children stay where they are, and rows keep their order otherwise.
    /// </summary>
    [AddComponentMenu("SOSXR/Settings/UI/Audio Volume Tag Row Sorter")]
    [DisallowMultipleComponent]
    public class AudioVolumeTagRowSorter : MonoBehaviour
    {
        private void OnEnable()
        {
            Sort();
        }


        [ContextMenu("Sort rows")]
        public void Sort()
        {
            var rows = new List<AudioVolumeTagRow>();
            var slots = new List<int>();

            for (var i = 0; i < transform.childCount; i++)
            {
                if (transform.GetChild(i).TryGetComponent(out AudioVolumeTagRow row) && TagOf(row) != null)
                {
                    rows.Add(row);
                    slots.Add(i);
                }
            }

            var ordered = Order(rows);

            for (var i = 0; i < ordered.Count; i++)
            {
                ordered[i].transform.SetSiblingIndex(slots[i]);
            }
        }


        /// <summary>Depth-first: each row, then the rows of its members, keeping the given order among siblings.</summary>
        internal static List<AudioVolumeTagRow> Order(List<AudioVolumeTagRow> rows)
        {
            var result = new List<AudioVolumeTagRow>(rows.Count);
            var hasRow = new HashSet<AudioVolumeTag>();

            foreach (var row in rows)
            {
                hasRow.Add(TagOf(row));
            }

            foreach (var row in rows)
            {
                // Roots: tags without a group, or whose group has no row here.
                var group = TagOf(row).Group;

                if (group == null || !hasRow.Contains(group))
                {
                    Visit(row, rows, result);
                }
            }

            // A loop in the groups would leave rows out; keep them rather than lose them.
            foreach (var row in rows)
            {
                if (!result.Contains(row))
                {
                    result.Add(row);
                }
            }

            return result;
        }


        private static void Visit(AudioVolumeTagRow row, List<AudioVolumeTagRow> rows, List<AudioVolumeTagRow> result)
        {
            if (result.Contains(row))
            {
                return;
            }

            result.Add(row);
            var tag = TagOf(row);

            foreach (var other in rows)
            {
                if (TagOf(other).Group == tag)
                {
                    Visit(other, rows, result);
                }
            }
        }


        private static AudioVolumeTag TagOf(AudioVolumeTagRow row)
        {
            if (row.Tag != null)
            {
                return row.Tag;
            }

            return row.TryGetComponent(out SliderSettingBinding binding) ? binding.Setting as AudioVolumeTag : null;
        }
    }
}
