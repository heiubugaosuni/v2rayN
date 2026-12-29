namespace v2rayN.Views;

public partial class QuickRouteWindow
{
    private readonly RoutingRuleSettingViewModel _routingViewModel;
    public string Domain { get; private set; } = string.Empty;
    public string SelectedRuleId => cmbRule.SelectedValue as string ?? string.Empty;
    public string OutboundTag => (cmbRule.SelectedItem as RuleChoice)?.OutboundTag
        ?? (rbDirect.IsChecked == true ? Global.DirectTag : Global.ProxyTag);

    public QuickRouteWindow(RoutingRuleSettingViewModel routingViewModel)
    {
        InitializeComponent();
        ViewModel = routingViewModel;
        _routingViewModel = routingViewModel;
        txtRoutingName.Text = routingViewModel.SelectedRouting.Remarks;
        rbProxy.Checked += (_, _) => RefreshRules();
        rbDirect.Checked += (_, _) => RefreshRules();
        Loaded += (_, _) => txtDomain.Focus();
        RefreshRules();
    }

    private void RefreshRules()
    {
        var isDirect = rbDirect.IsChecked == true;
        var choices = _routingViewModel.RulesItems
            .Where(rule => rule.Enabled
                && rule.RuleType != ERuleType.DNS
                && (isDirect
                    ? string.Equals(rule.OutboundTag, Global.DirectTag, StringComparison.OrdinalIgnoreCase)
                    : IsProxyOutbound(rule.OutboundTag)))
            .Select(rule =>
            {
                var extraConditions = new List<string>();
                if (!string.IsNullOrWhiteSpace(rule.Port)) extraConditions.Add("端口");
                if (!string.IsNullOrWhiteSpace(rule.Network)) extraConditions.Add("网络");
                if (rule.InboundTag?.Count > 0) extraConditions.Add("入站");
                if (rule.Ip?.Count > 0) extraConditions.Add("IP");
                if (rule.Protocol?.Count > 0) extraConditions.Add("协议");
                if (rule.Process?.Count > 0) extraConditions.Add("进程");

                var name = string.IsNullOrWhiteSpace(rule.Remarks)
                    ? $"{rule.OutboundTag} — {rule.Domains}"
                    : rule.Remarks;
                var outboundName = string.Equals(rule.OutboundTag, Global.ProxyTag, StringComparison.OrdinalIgnoreCase)
                    ? "proxy"
                    : string.Equals(rule.OutboundTag, Global.DirectTag, StringComparison.OrdinalIgnoreCase)
                        ? "direct"
                        : $"指定节点：{rule.OutboundTag}";

                name += $"（{outboundName}）";
                if (extraConditions.Count > 0)
                    name += $"（另含{string.Join("、", extraConditions)}条件）";

                return new RuleChoice
                {
                    Id = rule.Id,
                    OutboundTag = string.IsNullOrWhiteSpace(rule.OutboundTag) ? Global.ProxyTag : rule.OutboundTag,
                    Text = name
                };
            }).ToList();

        cmbRule.ItemsSource = choices;
        cmbRule.SelectedIndex = choices.Count > 0 ? 0 : -1;
        btnAdd.IsEnabled = choices.Count > 0;
        txtHint.Text = choices.Count > 0
            ? (isDirect
                ? "显示直连规则。"
                : "代理列表包含默认 proxy 和手动指定节点的出站规则；选择后会保留该规则原有的出站标签及其他匹配条件。")
            : (isDirect
                ? "当前规则集中没有已启用的 direct 子规则。"
                : "当前规则集中没有已启用的代理或指定节点子规则。");
    }

    private void btnAdd_Click(object sender, RoutedEventArgs e)
    {
        if (!TryNormalizeDomain(txtDomain.Text, out var domain))
        {
            MessageBox.Show(this, "请输入有效域名，例如 example.com。", "快捷路由", MessageBoxButton.OK, MessageBoxImage.Warning);
            txtDomain.Focus();
            return;
        }
        if (string.IsNullOrWhiteSpace(SelectedRuleId))
        {
            MessageBox.Show(this, "请选择目标子规则。", "快捷路由", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        Domain = domain;
        DialogResult = true;
    }

    private static bool TryNormalizeDomain(string input, out string domain)
    {
        domain = (input ?? string.Empty).Trim();
        if (domain.StartsWith("domain:", StringComparison.OrdinalIgnoreCase)) domain = domain[7..];
        if (Uri.TryCreate(domain, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            domain = uri.Host;
        else if (Uri.TryCreate($"https://{domain}", UriKind.Absolute, out var parsed))
            domain = parsed.Host;

        domain = domain.Trim().TrimEnd('.');
        if (domain.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
            domain = domain[4..];
        domain = domain.ToLowerInvariant();

        return domain.Length > 0 && !domain.Any(char.IsWhiteSpace)
            && Uri.CheckHostName(domain) == UriHostNameType.Dns;
    }

    private static bool IsProxyOutbound(string? outboundTag)
    {
        if (string.IsNullOrWhiteSpace(outboundTag))
            return false;

        return !string.Equals(outboundTag, Global.DirectTag, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(outboundTag, Global.BlockTag, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(outboundTag, Global.DnsOutboundTag, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(outboundTag, Global.DirectDnsTag, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class RuleChoice
    {
        public string Id { get; init; } = string.Empty;
        public string OutboundTag { get; init; } = string.Empty;
        public string Text { get; init; } = string.Empty;
    }
}