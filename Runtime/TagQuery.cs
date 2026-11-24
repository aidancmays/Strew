using System;
using System.Collections.Generic;
using GameplayTags;
using UnityEngine;

namespace Strew
{
    /// <summary>
    /// Which tags an item must (and must not) have. Tags match hierarchically: an item tagged Candle (parent Light)
    /// matches a query for Light. An empty query matches everything.
    /// </summary>
    [Serializable]
    public class TagQuery
    {
        [Tooltip("The item must have every one of these (or a descendant).")]
        public List<GameplayTag> all = new List<GameplayTag>();
        [Tooltip("The item must have at least one of these (or a descendant). Empty = no such rule.")]
        public List<GameplayTag> any = new List<GameplayTag>();
        [Tooltip("The item must have none of these (nor a descendant).")]
        public List<GameplayTag> none = new List<GameplayTag>();

        public bool IsEmpty => Count(all) == 0 && Count(any) == 0 && Count(none) == 0;

        /// <summary>Do these tags satisfy the query? Null tags count as no tags.</summary>
        public bool Matches(IReadOnlyList<GameplayTag> tags)
        {
            if (all != null)
                foreach (GameplayTag wanted in all)
                    if (wanted != null && !Has(tags, wanted)) return false;

            if (Count(any) > 0)
            {
                bool found = false;
                foreach (GameplayTag wanted in any)
                {
                    if (wanted != null && Has(tags, wanted))
                    {
                        found = true;
                        break;
                    }
                }
                if (!found) return false;
            }

            if (none != null)
                foreach (GameplayTag refused in none)
                    if (refused != null && Has(tags, refused)) return false;

            return true;
        }

        /// <summary>Does any of the tags count as <paramref name="wanted"/> (it or a descendant)?</summary>
        public static bool Has(IReadOnlyList<GameplayTag> tags, GameplayTag wanted)
        {
            if (tags == null) return false;
            for (int i = 0; i < tags.Count; i++)
                if (tags[i] != null && tags[i].Is(wanted)) return true;
            return false;
        }

        static int Count(List<GameplayTag> list)
        {
            if (list == null) return 0;
            int n = 0;
            foreach (GameplayTag tag in list)
                if (tag != null) n++;
            return n;
        }
    }
}
