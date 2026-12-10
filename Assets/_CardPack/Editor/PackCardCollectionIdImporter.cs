using UnityEditor;

namespace Pokemon.CardPack.Editor
{
    internal sealed class PackCardCollectionIdImporter : AssetPostprocessor
    {
        /// <summary>把卡面资源的 GUID 写入运行时数据，复制卡面后分配独立的收藏标识。</summary>
        /// <param name="imported">本次新建或重新导入的资源路径。</param>
        /// <param name="deleted">已删除的资源路径。</param>
        /// <param name="moved">移动后的资源路径。</param>
        /// <param name="previous">移动前的资源路径。</param>
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] previous)
        {
            foreach (string path in imported)
            {
                if (!path.EndsWith(".asset") || AssetDatabase.GetMainAssetTypeAtPath(path) != typeof(PackCard))
                    continue;
                var card = AssetDatabase.LoadAssetAtPath<PackCard>(path);
                string id = AssetDatabase.AssetPathToGUID(path);
                if (card.CollectionId == id) continue;
                using (var data = new SerializedObject(card))
                {
                    data.FindProperty("collectionId").stringValue = id;
                    data.ApplyModifiedPropertiesWithoutUndo();
                }
                AssetDatabase.SaveAssetIfDirty(card);
            }
        }
    }
}
