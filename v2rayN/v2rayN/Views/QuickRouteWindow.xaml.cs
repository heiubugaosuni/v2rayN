namespace v2rayN.Views;

public partial class QuickRouteWindow
{
    private readonly RoutingRuleSettingViewModel _routingViewModel;
    public string Domain { get; private set; } = string.Empty;
    public string SelectedRuleId => cmbRule.SelectedValue as string ?? string.Empty;
    public string OutboundTag => rbDirect.IsChecked == true ? "direct" : "proxy";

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
        var outboundTag = OutboundTag;
        var choices = _routingViewModel.RulesItems
            .Where(rule => rule.Enabled
                && string.Equals(rule.OutboundTag, outboundTag, StringComparison.OrdinalIgnoreCase))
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

                if (extraConditions.Count > 0)
                    name += $"（另含{string.Join("、", extraConditions)}条件）";

                return new RuleChoice
                {
                    Id = rule.Id,
                    Text = name
                };
            }).ToList();

        cmbRule.ItemsSource = choices;
        cmbRule.SelectedIndex = choices.Count > 0 ? 0 : -1;
        btnAdd.IsEnabled = choices.Count > 0;
        txtHint.Text = choices.Count > 0
            ? "显示所有已启用且出站类型匹配的子规则。若规则还包含端口、IP、协议等条件，新域名仍会受这些条件约束。"
            : $"当前规则集中没有已启用且出站为{(outboundTag == "proxy" ? "代理" : "直连")}的子规则。";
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

    private sealed class RuleChoice
    {
        public string Id { get; init; } = string.Empty;
        public string Text { get; init; } = string.Empty;
    }
}