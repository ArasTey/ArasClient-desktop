namespace ServiceLib.Handler.Data;

public class ConfigDbQuery
{
    public static async Task<List<SubItem>?> SubItems()
    {
        return await SQLiteHelper.Instance.TableAsync<SubItem>().OrderBy(t => t.Sort).ToListAsync();
    }

    public static async Task<List<SubItem>?> SubscriptionSubItems()
    {
        return await SQLiteHelper.Instance.TableAsync<SubItem>()
            .Where(t => t.SubItemType == ESubItemType.Subscription)
            .OrderBy(t => t.Sort)
            .ToListAsync();
    }

    /// <summary>Only the local desktop workflow consumes this narrow, verified projection.</summary>
    internal static async Task<List<SubItem>> SubscriptionSubItemsForDesktop()
    {
        const string sql = """
            SELECT s.Id, s.Remarks, s.Url, s.Enabled, s.SubItemType, s.Sort,
                   0 AS ReadComplete, s.rowid AS RowOrder
              FROM SubItem s WHERE s.SubItemType = ?
            UNION ALL SELECT ?, '', '', 0, 0, 0, 1, 0
             ORDER BY ReadComplete, Sort, RowOrder
            """;
        var marker = VerifiedLocalRows.NewMarker();
        var rows = await SQLiteHelper.Instance.QueryAsync<SubItem>(sql, (int)ESubItemType.Subscription, marker);
        return VerifiedLocalRows.RequireComplete(rows, marker, static item => item.Id);
    }

    public static async Task<SubItem?> GetSubItem(string? subid)
    {
        return await SQLiteHelper.Instance.TableAsync<SubItem>().FirstOrDefaultAsync(t => t.Id == subid);
    }

    public static async Task<List<ProfileItem>?> ProfileItems(string subid)
    {
        if (subid.IsNullOrEmpty())
        {
            return await SQLiteHelper.Instance.TableAsync<ProfileItem>().ToListAsync();
        }
        else
        {
            return await SQLiteHelper.Instance.TableAsync<ProfileItem>().Where(t => t.Subid == subid).ToListAsync();
        }
    }

    public static async Task<List<string>?> ProfileItemIndexes(string subid)
    {
        return (await ProfileItems(subid))?.Select(t => t.IndexId)?.ToList();
    }

    public static Task<List<ProfileItemModel>?> ProfileModels(string subid, string filter)
        => ProfileModelsCore(subid, filter, requireComplete: false);

    internal static Task<List<ProfileItemModel>?> ProfileModelsForDesktop(string subid, string filter)
        => ProfileModelsCore(subid, filter, requireComplete: true);

    private static async Task<List<ProfileItemModel>?> ProfileModelsCore(string subid, string filter, bool requireComplete)
    {
        var sql = @"select a.IndexId
                           ,a.ConfigType
                           ,a.Remarks
                           ,a.Address
                           ,a.Port
                           ,a.Network
                           ,a.StreamSecurity
                           ,a.Subid
                           ,b.remarks as subRemarks";
        if (requireComplete)
            sql += ", 0 AS ReadComplete, a.rowid AS RowOrder";
        sql += @" from ProfileItem a
                        left join SubItem b on a.subid = b.id
                        where 1=1 ";
        var args = new List<object>();
        if (subid.IsNotEmpty())
        {
            sql += " and a.subid = ?";
            args.Add(subid);
        }
        if (filter.IsNotEmpty())
        {
            var likePattern = $"%{filter}%";
            sql += " and (a.remarks like ? or a.address like ?) ";
            args.Add(likePattern);
            args.Add(likePattern);
        }

        if (!requireComplete)
            return await SQLiteHelper.Instance.QueryAsync<ProfileItemModel>(sql, args.ToArray());

        var marker = VerifiedLocalRows.NewMarker();
        sql += " UNION ALL SELECT ?, 0, '', '', 0, '', '', '', '', 1, 0 ORDER BY ReadComplete, RowOrder";
        args.Add(marker);
        var rows = await SQLiteHelper.Instance.QueryAsync<ProfileItemModel>(sql, args.ToArray());
        return VerifiedLocalRows.RequireComplete(rows, marker, static row => row.IndexId);
    }

    public static async Task<ProfileItem?> GetProfileItem(string indexId)
    {
        if (indexId.IsNullOrEmpty())
        {
            return null;
        }
        return await SQLiteHelper.Instance.TableAsync<ProfileItem>().FirstOrDefaultAsync(it => it.IndexId == indexId);
    }

    public static async Task<List<ProfileItem>> GetProfileItemsByIndexIds(IEnumerable<string> indexIds)
    {
        var ids = indexIds.Where(id => !id.IsNullOrEmpty()).Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        if (ids.Count <= Global.SqliteMaxBatchSize)
        {
            return await SQLiteHelper.Instance.TableAsync<ProfileItem>()
                .Where(it => ids.Contains(it.IndexId))
                .ToListAsync();
        }

        var items = new List<ProfileItem>();
        for (var size = 0; size < ids.Count; size += Global.SqliteMaxBatchSize)
        {
            var chunk = ids.Skip(size).Take(Global.SqliteMaxBatchSize).ToList();
            var chunkItems = await SQLiteHelper.Instance.TableAsync<ProfileItem>()
                .Where(it => chunk.Contains(it.IndexId))
                .ToListAsync();

            items.AddRange(chunkItems);
        }

        return items;
    }

    public static async Task<Dictionary<string, ProfileItem>> GetProfileItemsByIndexIdsAsMap(IEnumerable<string> indexIds)
    {
        var items = await GetProfileItemsByIndexIds(indexIds);
        return items.ToDictionary(it => it.IndexId);
    }

    public static async Task<List<ProfileItem>> GetProfileItemsOrderedByIndexIds(IEnumerable<string> indexIds)
    {
        var ids = indexIds.Where(id => !id.IsNullOrEmpty()).Distinct().ToList();
        var items = await GetProfileItemsByIndexIds(ids);
        var itemMap = items.ToDictionary(it => it.IndexId);

        return ids.Select(itemMap.GetValueOrDefault)
            .Where(item => item != null)
            .ToList();
    }

    public static async Task<ProfileItem?> GetProfileItemViaRemarks(string? remarks)
    {
        if (remarks.IsNullOrEmpty())
        {
            return null;
        }
        return await SQLiteHelper.Instance.TableAsync<ProfileItem>().FirstOrDefaultAsync(it => it.Remarks == remarks);
    }

    /// <summary>
    /// PattN: every profile named <paramref name="name" />, the names told apart without the spaces around them, as the
    /// lists that offer them show them, exactly and case by case (PattNG ByName). A reference by name, such as the
    /// exit-node of an Aether profile, can so tell a name no profile has from one several have, where
    /// <see cref="GetProfileItemViaRemarks" /> gives the first of them. None for a blank name.
    /// </summary>
    public static async Task<List<ProfileItem>> GetProfileItemsViaRemarksAsync(string? name)
    {
        var wanted = KotlinText.TrimOrNull(name) ?? string.Empty;
        if (wanted.Length == 0)
        {
            return [];
        }
        // The query only narrows the rows down to names that hold the wanted one; the match itself is made here.
        var candidates = await SQLiteHelper.Instance.TableAsync<ProfileItem>()
            .Where(it => it.Remarks.Contains(wanted))
            .ToListAsync();
        return candidates.Where(it => KotlinText.Trim(it.Remarks ?? string.Empty) == wanted).ToList();
    }

    public static async Task<List<RoutingItem>?> RoutingItems()
    {
        return await SQLiteHelper.Instance.TableAsync<RoutingItem>().OrderBy(t => t.Sort).ToListAsync();
    }

    public static async Task<RoutingItem?> GetRoutingItem(string id)
    {
        return await SQLiteHelper.Instance.TableAsync<RoutingItem>().FirstOrDefaultAsync(it => it.Id == id);
    }

    public static async Task<List<DNSItem>?> DNSItems()
    {
        return await SQLiteHelper.Instance.TableAsync<DNSItem>().ToListAsync();
    }

    public static async Task<DNSItem?> GetDNSItem(ECoreType eCoreType)
    {
        return await SQLiteHelper.Instance.TableAsync<DNSItem>().FirstOrDefaultAsync(it => it.CoreType == eCoreType);
    }

    public static async Task<List<FullConfigTemplateItem>?> FullConfigTemplateItem()
    {
        return await SQLiteHelper.Instance.TableAsync<FullConfigTemplateItem>().ToListAsync();
    }

    public static async Task<FullConfigTemplateItem?> GetFullConfigTemplateItem(ECoreType eCoreType)
    {
        return await SQLiteHelper.Instance.TableAsync<FullConfigTemplateItem>().FirstOrDefaultAsync(it => it.CoreType == eCoreType);
    }
}
