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
                && string.Equals(rule.OutboundTag, outboundTag, StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(rule.Port)
                && string.IsNullOrWhiteSpace(rule.Network)
                && (rule.InboundTag == null || rule.InboundTag.Count == 0)
                && (rule.Ip == null || rule.Ip.Count == 0)
                && (rule.Protocol == null || rule.Protocol.Count == 0)
                && (rule.Process == null || rule.Process.Count == 0))
            .Select(rule => new RuleChoice
            {
                Id = rule.Id,
                Text = string.IsNullOrWhiteSpace(rule.Remarks) ? $"{rule.OutboundTag} — {rule.Domains}" : rule.Remarks
            }).ToList();

        cmbRule.ItemsSource = choices;
        cmbRule.SelectedIndex = choices.Count > 0 ? 0 : -1;
        btnAdd.IsEnabled = choices.Count > 0;
        txtHint.Text = choices.Count > 0
            ? "只显示已启用、仅按域名匹配的子规则。添加时不会改变原有匹配条件。"
            : $"没有找到可安全追加域名的{(outboundTag == "proxy" ? "代理" : "直连")}子规则。请先建立一条仅按域名匹配的规则。";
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