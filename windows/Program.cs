using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MassaHostFaturas;

public class Client { public long Id{get;set;} public string Name{get;set;}=""; public string Phone{get;set;}=""; public double Value{get;set;} public int DueDay{get;set;}=10; }
public class Invoice { public long Id{get;set;} public long ClientId{get;set;} public string ClientName{get;set;}=""; public string Phone{get;set;}=""; public double Value{get;set;} public int DueDay{get;set;} public int Month{get;set;} public int Year{get;set;} public bool Paid{get;set;} }
public class Contact { public string Name{get;set;}=""; public string Phone{get;set;}=""; }
public class Data {
    public string Biz{get;set;}="Massa Host";
    public string Pix{get;set;}="82996550478";
    public List<Client> Clients{get;set;}=new();
    public List<Invoice> Invoices{get;set;}=new();
    public List<Contact> Contacts{get;set;}=new();
}

public class MainForm : Form
{
    private Data data = new();
    private string dataPath;
    private readonly CultureInfo br = new("pt-BR");
    private Label summaryLabel = new();
    private ListBox clientList = new(), invoiceList = new(), contactList = new();
    private TextBox nameBox=new(), phoneBox=new(), valueBox=new(), dueBox=new();
    private TextBox bizBox=new(), pixBox=new();
    private Client? editing;

    public MainForm()
    {
        Text = "Massa Host Faturas";
        Font = new Font("Segoe UI", 15);
        Width = 980; Height = 760;
        StartPosition = FormStartPosition.CenterScreen;
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MassaHostFaturas");
        Directory.CreateDirectory(dir);
        dataPath = Path.Combine(dir, "dados.json");
        LoadData();

        var tabs = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 15) };
        tabs.TabPages.Add(HomeTab());
        tabs.TabPages.Add(ClientsTab());
        tabs.TabPages.Add(InvoicesTab());
        tabs.TabPages.Add(ContactsTab());
        tabs.TabPages.Add(SettingsTab());
        Controls.Add(tabs);
        RefreshAll();
    }

    private void LoadData()
    {
        try { if (File.Exists(dataPath)) data = JsonSerializer.Deserialize<Data>(File.ReadAllText(dataPath)) ?? new Data(); }
        catch { data = new Data(); }
    }
    private void SaveData() => File.WriteAllText(dataPath, JsonSerializer.Serialize(data, new JsonSerializerOptions{WriteIndented=true}));
    private string Money(double v) => v.ToString("C", br);
    private string MonthName(int m) => br.DateTimeFormat.GetMonthName(m + 1);

    private Button BigButton(string text, EventHandler click)
    {
        var b = new Button { Text = text, Height = 58, Width = 760, Font = new Font("Segoe UI", 15), AccessibleName = text };
        b.Click += click; return b;
    }
    private Label Lbl(string text) => new() { Text = text, AutoSize = true, Font = new Font("Segoe UI", 15, FontStyle.Bold) };
    private TextBox Box(string accessibleName)
    {
        return new TextBox { Width = 760, Height = 44, Font = new Font("Segoe UI", 16), AccessibleName = accessibleName };
    }
    private FlowLayoutPanel Panel()
    {
        return new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
            WrapContents = false, AutoScroll = true, Padding = new Padding(24) };
    }

    private TabPage HomeTab()
    {
        var page = new TabPage("Início");
        var p = Panel();
        p.Controls.Add(new Label { Text = "Massa Host", Font = new Font("Segoe UI", 26, FontStyle.Bold), AutoSize = true });
        summaryLabel = new Label { AutoSize = true, Font = new Font("Segoe UI", 16), MaximumSize = new Size(820, 0) };
        p.Controls.Add(summaryLabel);
        p.Controls.Add(BigButton("Gerar faturas deste mês para todos os clientes", (s,e)=>GenerateAll()));
        p.Controls.Add(BigButton("Atualizar resumo", (s,e)=>RefreshAll()));
        page.Controls.Add(p); return page;
    }

    private TabPage ClientsTab()
    {
        var page = new TabPage("Clientes");
        var p = Panel();
        p.Controls.Add(Lbl("Nome do cliente")); nameBox = Box("Nome do cliente"); p.Controls.Add(nameBox);
        p.Controls.Add(BigButton("Escolher da lista de contatos importados", (s,e)=>{
            MessageBox.Show("Vá até a aba Contatos, escolha um contato e toque em Usar este contato. " +
                "Se a lista estiver vazia, importe seus contatos por lá primeiro.", "Contatos");
        }));
        p.Controls.Add(Lbl("WhatsApp do cliente, com DDD, só números")); phoneBox = Box("WhatsApp do cliente, com DDD, só números"); p.Controls.Add(phoneBox);
        p.Controls.Add(Lbl("Valor em reais")); valueBox = Box("Valor em reais"); valueBox.Text = ""; p.Controls.Add(valueBox);
        p.Controls.Add(Lbl("Dia do vencimento, de 1 a 31")); dueBox = Box("Dia do vencimento"); dueBox.Text = "10"; p.Controls.Add(dueBox);
        p.Controls.Add(BigButton("Salvar cliente", (s,e)=>SaveClient()));
        p.Controls.Add(BigButton("Limpar campos para cadastrar outro cliente", (s,e)=>ClearClientForm()));
        p.Controls.Add(Lbl("Clientes cadastrados. Selecione um para editar."));
        clientList = new ListBox { Width = 760, Height = 220, Font = new Font("Segoe UI", 15), AccessibleName = "Clientes cadastrados" };
        clientList.SelectedIndexChanged += (s,e)=>{
            if (clientList.SelectedIndex >= 0 && clientList.SelectedIndex < data.Clients.Count)
            {
                editing = data.Clients[clientList.SelectedIndex];
                nameBox.Text = editing.Name; phoneBox.Text = editing.Phone;
                valueBox.Text = editing.Value.ToString("0.00", br); dueBox.Text = editing.DueDay.ToString();
            }
        };
        p.Controls.Add(clientList);
        p.Controls.Add(BigButton("Excluir cliente selecionado", (s,e)=>{
            if (editing == null) { MessageBox.Show("Selecione um cliente na lista primeiro."); return; }
            data.Clients.Remove(editing); editing = null; SaveData(); ClearClientForm(); RefreshAll();
            MessageBox.Show("Cliente excluído.");
        }));
        page.Controls.Add(p); return page;
    }

    private void ClearClientForm()
    {
        editing = null; nameBox.Text = ""; phoneBox.Text = ""; valueBox.Text = ""; dueBox.Text = "10";
        nameBox.Focus();
    }

    private void SaveClient()
    {
        string name = nameBox.Text.Trim();
        string phone = Regex.Replace(phoneBox.Text, "[^0-9]", "");
        if (name.Length == 0) { MessageBox.Show("Escreva o nome do cliente."); nameBox.Focus(); return; }
        if (phone.Length < 10) { MessageBox.Show("Escreva o WhatsApp com DDD, só números."); phoneBox.Focus(); return; }
        if (!double.TryParse(valueBox.Text.Replace(".", ","), NumberStyles.Any, br, out double val) || val <= 0)
        { MessageBox.Show("Digite o valor em reais."); valueBox.Focus(); return; }
        if (!int.TryParse(dueBox.Text, out int due)) due = 10;
        due = Math.Clamp(due, 1, 31);
        if (editing == null)
            data.Clients.Add(new Client { Id = DateTimeOffset.Now.ToUnixTimeMilliseconds(), Name = name, Phone = phone, Value = val, DueDay = due });
        else { editing.Name = name; editing.Phone = phone; editing.Value = val; editing.DueDay = due; }
        SaveData(); ClearClientForm(); RefreshAll();
        MessageBox.Show("Cliente " + name + " salvo.");
    }

    private bool GenerateFor(Client c)
    {
        var now = DateTime.Now;
        if (data.Invoices.Any(v => v.ClientId == c.Id && v.Month == now.Month - 1 && v.Year == now.Year)) return false;
        data.Invoices.Add(new Invoice { Id = DateTimeOffset.Now.ToUnixTimeMilliseconds() + c.Id % 1000,
            ClientId = c.Id, ClientName = c.Name, Phone = c.Phone, Value = c.Value, DueDay = c.DueDay,
            Month = now.Month - 1, Year = now.Year, Paid = false });
        return true;
    }
    private void GenerateAll()
    {
        if (data.Clients.Count == 0) { MessageBox.Show("Cadastre um cliente primeiro, na aba Clientes."); return; }
        int created = data.Clients.Count(c => GenerateFor(c));
        SaveData(); RefreshAll();
        MessageBox.Show(created > 0 ? created + " faturas geradas. Veja na aba Faturas."
                                     : "As faturas deste mês já estavam geradas.");
    }

    private Invoice? SelectedInvoice()
    {
        var now = DateTime.Now;
        var list = data.Invoices.Where(v => v.Month == now.Month - 1 && v.Year == now.Year).ToList();
        return invoiceList.SelectedIndex >= 0 && invoiceList.SelectedIndex < list.Count
            ? list[invoiceList.SelectedIndex] : null;
    }

    private string InvoiceMessage(Invoice v) =>
        $"Olá, {v.ClientName}! Tudo bem?\n\nAqui é da {data.Biz}. Sua fatura referente a {MonthName(v.Month)} de {v.Year} está pronta.\n\n" +
        $"Valor: {Money(v.Value)}\nVencimento: dia {v.DueDay}\n\nPara pagar, use nossa chave Pix:\n{data.Pix}\n\n" +
        "Depois do pagamento, me envie o comprovante por aqui, por favor. Muito obrigado!";

    private TabPage InvoicesTab()
    {
        var page = new TabPage("Faturas");
        var p = Panel();
        p.Controls.Add(Lbl("Faturas deste mês. Selecione uma fatura."));
        invoiceList = new ListBox { Width = 760, Height = 300, Font = new Font("Segoe UI", 15), AccessibleName = "Faturas deste mês" };
        p.Controls.Add(invoiceList);
        p.Controls.Add(BigButton("Gerar faturas deste mês para todos", (s,e)=>GenerateAll()));
        p.Controls.Add(BigButton("Enviar cobrança pelo WhatsApp", (s,e)=>{
            var v = SelectedInvoice();
            if (v == null) { MessageBox.Show("Selecione uma fatura na lista primeiro."); return; }
            string phone = v.Phone.StartsWith("55") ? v.Phone : "55" + v.Phone;
            string url = "https://wa.me/" + phone + "?text=" + Uri.EscapeDataString(InvoiceMessage(v));
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }));
        p.Controls.Add(BigButton("Marcar fatura selecionada como paga ou não paga", (s,e)=>{
            var v = SelectedInvoice();
            if (v == null) { MessageBox.Show("Selecione uma fatura na lista primeiro."); return; }
            v.Paid = !v.Paid; SaveData(); RefreshAll();
            MessageBox.Show(v.Paid ? "Fatura marcada como paga." : "Fatura marcada como aberta.");
        }));
        p.Controls.Add(BigButton("Excluir fatura selecionada", (s,e)=>{
            var v = SelectedInvoice();
            if (v == null) { MessageBox.Show("Selecione uma fatura na lista primeiro."); return; }
            data.Invoices.Remove(v); SaveData(); RefreshAll(); MessageBox.Show("Fatura excluída.");
        }));
        page.Controls.Add(p); return page;
    }

    private TabPage ContactsTab()
    {
        var page = new TabPage("Contatos");
        var p = Panel();
        p.Controls.Add(new Label { AutoSize = true, MaximumSize = new Size(820,0),
            Text = "Importe a lista de contatos do seu celular (arquivo vCard, que termina em .vcf, " +
                   "exportado dos contatos do Android) ou uma planilha CSV com nome e telefone. " +
                   "Depois escolha um contato para preencher o cadastro do cliente." });
        p.Controls.Add(BigButton("Importar contatos de um arquivo", (s,e)=>ImportContacts()));
        p.Controls.Add(Lbl("Contatos importados. Selecione um contato."));
        contactList = new ListBox { Width = 760, Height = 300, Font = new Font("Segoe UI", 15), AccessibleName = "Contatos importados" };
        p.Controls.Add(contactList);
        p.Controls.Add(BigButton("Usar este contato no cadastro de cliente", (s,e)=>{
            if (contactList.SelectedIndex < 0 || contactList.SelectedIndex >= data.Contacts.Count)
            { MessageBox.Show("Selecione um contato na lista primeiro."); return; }
            var c = data.Contacts[contactList.SelectedIndex];
            editing = null; nameBox.Text = c.Name; phoneBox.Text = c.Phone; valueBox.Text = "";
            MessageBox.Show("Contato " + c.Name + " preenchido na aba Clientes. Agora digite o valor e salve.");
        }));
        page.Controls.Add(p); return page;
    }

    private void ImportContacts()
    {
        using var dlg = new OpenFileDialog { Filter = "Contatos (*.vcf;*.csv)|*.vcf;*.csv|Todos os arquivos (*.*)|*.*",
            Title = "Escolha o arquivo de contatos" };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        string text = File.ReadAllText(dlg.FileName);
        int added = 0;
        if (dlg.FileName.EndsWith(".vcf", StringComparison.OrdinalIgnoreCase))
        {
            foreach (var card in Regex.Split(text, "BEGIN:VCARD"))
            {
                var fn = Regex.Match(card, @"(?im)^FN[^:]*:(.+)$");
                var tel = Regex.Match(card, @"(?im)^TEL[^:]*:(.+)$");
                if (!tel.Success) continue;
                string phone = Regex.Replace(tel.Groups[1].Value, "[^0-9]", "");
                if (phone.StartsWith("55") && phone.Length > 11) phone = phone.Substring(2);
                string name = fn.Success ? fn.Groups[1].Value.Trim() : phone;
                if (phone.Length >= 10 && !data.Contacts.Any(c => c.Phone == phone))
                { data.Contacts.Add(new Contact { Name = name, Phone = phone }); added++; }
            }
        }
        else
        {
            foreach (var line in text.Split('\n'))
            {
                var parts = line.Split(';', ',');
                if (parts.Length < 2) continue;
                string phone = Regex.Replace(parts[1], "[^0-9]", "");
                if (phone.StartsWith("55") && phone.Length > 11) phone = phone.Substring(2);
                string name = parts[0].Trim().Trim('"');
                if (phone.Length >= 10 && name.Length > 0 && !data.Contacts.Any(c => c.Phone == phone))
                { data.Contacts.Add(new Contact { Name = name, Phone = phone }); added++; }
            }
        }
        data.Contacts = data.Contacts.OrderBy(c => c.Name).ToList();
        SaveData(); RefreshAll();
        MessageBox.Show(added + " contatos importados.");
    }

    private TabPage SettingsTab()
    {
        var page = new TabPage("Ajustes");
        var p = Panel();
        p.Controls.Add(Lbl("Nome da revenda")); bizBox = Box("Nome da revenda"); bizBox.Text = data.Biz; p.Controls.Add(bizBox);
        p.Controls.Add(Lbl("Chave Pix")); pixBox = Box("Chave Pix"); pixBox.Text = data.Pix; p.Controls.Add(pixBox);
        p.Controls.Add(BigButton("Salvar ajustes", (s,e)=>{
            data.Biz = bizBox.Text.Trim(); data.Pix = pixBox.Text.Trim(); SaveData(); RefreshAll();
            MessageBox.Show("Ajustes salvos.");
        }));
        page.Controls.Add(p); return page;
    }

    private void RefreshAll()
    {
        var now = DateTime.Now;
        var month = data.Invoices.Where(v => v.Month == now.Month - 1 && v.Year == now.Year).ToList();
        double receive = month.Where(v => !v.Paid).Sum(v => v.Value);
        double received = month.Where(v => v.Paid).Sum(v => v.Value);
        summaryLabel.Text = $"Resumo de {MonthName(now.Month - 1)} de {now.Year}. " +
            $"A receber: {Money(receive)}, em {month.Count(v => !v.Paid)} faturas abertas. " +
            $"Já recebido: {Money(received)}. Clientes cadastrados: {data.Clients.Count}.";
        clientList.Items.Clear();
        foreach (var c in data.Clients) clientList.Items.Add($"{c.Name} — {Money(c.Value)} — vence dia {c.DueDay} — WhatsApp {c.Phone}");
        invoiceList.Items.Clear();
        foreach (var v in month) invoiceList.Items.Add($"{v.ClientName} — {Money(v.Value)} — vence dia {v.DueDay} — {(v.Paid ? "PAGA" : "ABERTA")}");
        contactList.Items.Clear();
        foreach (var c in data.Contacts) contactList.Items.Add($"{c.Name} — {c.Phone}");
    }
}

public static class Program
{
    [STAThread]
    public static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
