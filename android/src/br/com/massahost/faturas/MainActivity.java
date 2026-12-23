package br.com.massahost.faturas;

import android.app.Activity;
import android.content.Intent;
import android.content.SharedPreferences;
import android.graphics.Color;
import android.graphics.Typeface;
import android.net.Uri;
import android.database.Cursor;
import android.provider.ContactsContract;
import android.os.Bundle;
import android.speech.tts.TextToSpeech;
import android.text.InputType;
import android.view.Gravity;
import android.view.View;
import android.widget.Button;
import android.widget.EditText;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.TextView;
import android.widget.Toast;

import java.util.ArrayList;
import java.util.Calendar;
import java.util.Locale;

public class MainActivity extends Activity {
    private LinearLayout root;
    private SharedPreferences prefs;
    private TextToSpeech tts;
    private EditText pendingNameField;
    private EditText pendingPhoneField;
    private static final int PICK_CONTACT=42;

    static class Client {
        long id; String name; String phone; double value; int dueDay;
        Client(long i,String n,String p,double v,int d){id=i;name=n;phone=p;value=v;dueDay=d;}
    }
    static class Invoice {
        long id; long clientId; String clientName; String phone; double value; int dueDay;
        int month; int year; boolean paid;
        Invoice(long i,long c,String n,String p,double v,int d,int m,int y,boolean paid){
            id=i;clientId=c;clientName=n;phone=p;value=v;dueDay=d;month=m;year=y;this.paid=paid;}
    }

    private ArrayList<Client> clients = new ArrayList<>();
    private ArrayList<Invoice> invoices = new ArrayList<>();

    @Override protected void onCreate(Bundle b){
        super.onCreate(b);
        prefs = getSharedPreferences("massa_host", MODE_PRIVATE);
        loadData();
        tts = new TextToSpeech(this, status -> {
            if(status==TextToSpeech.SUCCESS) tts.setLanguage(new Locale("pt","BR"));
        });
        showHome();
    }
    @Override protected void onDestroy(){ if(tts!=null){tts.stop();tts.shutdown();} super.onDestroy(); }

    @Override protected void onActivityResult(int requestCode,int resultCode,Intent data){
        super.onActivityResult(requestCode,resultCode,data);
        if(requestCode==PICK_CONTACT && resultCode==RESULT_OK && data!=null && data.getData()!=null){
            Cursor cur=null;
            try{
                cur=getContentResolver().query(data.getData(),new String[]{
                    ContactsContract.CommonDataKinds.Phone.DISPLAY_NAME,
                    ContactsContract.CommonDataKinds.Phone.NUMBER},null,null,null);
                if(cur!=null && cur.moveToFirst()){
                    String n=cur.getString(0);
                    String num=cur.getString(1)==null?"":cur.getString(1).replaceAll("[^0-9]","");
                    if(num.startsWith("55") && num.length()>11) num=num.substring(2);
                    if(pendingNameField!=null && n!=null) pendingNameField.setText(n);
                    if(pendingPhoneField!=null) pendingPhoneField.setText(num);
                    announce("Contato "+n+" escolhido. Agora digite o valor e salve.");
                }
            }catch(Exception e){ announce("Não consegui ler esse contato."); }
            finally{ if(cur!=null) cur.close(); }
        }
    }

    // ---------- storage ----------
    private String enc(String s){ return Uri.encode(s==null?"":s); }
    private String dec(String s){ return Uri.decode(s); }
    private void loadData(){
        clients.clear(); invoices.clear();
        String cs = prefs.getString("clients","");
        if(cs.length()>0) for(String line: cs.split("\n")){
            String[] f=line.split("\t",-1); if(f.length<5) continue;
            clients.add(new Client(Long.parseLong(f[0]),dec(f[1]),dec(f[2]),
                Double.parseDouble(f[3]),Integer.parseInt(f[4])));
        }
        String is = prefs.getString("invoices","");
        if(is.length()>0) for(String line: is.split("\n")){
            String[] f=line.split("\t",-1); if(f.length<9) continue;
            invoices.add(new Invoice(Long.parseLong(f[0]),Long.parseLong(f[1]),dec(f[2]),dec(f[3]),
                Double.parseDouble(f[4]),Integer.parseInt(f[5]),Integer.parseInt(f[6]),
                Integer.parseInt(f[7]),Boolean.parseBoolean(f[8])));
        }
    }
    private void saveData(){
        StringBuilder cs=new StringBuilder();
        for(Client c:clients) cs.append(c.id).append('\t').append(enc(c.name)).append('\t')
            .append(enc(c.phone)).append('\t').append(c.value).append('\t').append(c.dueDay).append('\n');
        StringBuilder is=new StringBuilder();
        for(Invoice v:invoices) is.append(v.id).append('\t').append(v.clientId).append('\t')
            .append(enc(v.clientName)).append('\t').append(enc(v.phone)).append('\t').append(v.value)
            .append('\t').append(v.dueDay).append('\t').append(v.month).append('\t').append(v.year)
            .append('\t').append(v.paid).append('\n');
        prefs.edit().putString("clients",cs.toString()).putString("invoices",is.toString()).apply();
    }
    private String bizName(){ return prefs.getString("biz","Massa Host"); }
    private String pixKey(){ return prefs.getString("pix","82996550478"); }
    private double defaultValue(){ return Double.parseDouble(prefs.getString("defaultValue","50")); }

    // ---------- ui helpers ----------
    private int dp(int v){ return (int)(v*getResources().getDisplayMetrics().density); }
    private void setScreen(String title){
        ScrollView sv=new ScrollView(this);
        sv.setBackgroundColor(Color.WHITE);
        root=new LinearLayout(this);
        root.setOrientation(LinearLayout.VERTICAL);
        root.setPadding(dp(20),dp(24),dp(20),dp(32));
        sv.addView(root);
        setContentView(sv);
        TextView t=new TextView(this);
        t.setText(title); t.setTextSize(30); t.setTypeface(Typeface.DEFAULT_BOLD);
        t.setTextColor(Color.rgb(10,40,90)); t.setAccessibilityHeading(true);
        root.addView(t);
        addSpace(12);
    }
    private void addSpace(int h){ View v=new View(this); v.setLayoutParams(new LinearLayout.LayoutParams(-1,dp(h))); root.addView(v); }
    private TextView addText(String s,float size,boolean bold){
        TextView t=new TextView(this); t.setText(s); t.setTextSize(size);
        t.setTextColor(Color.BLACK); if(bold) t.setTypeface(Typeface.DEFAULT_BOLD);
        t.setPadding(0,dp(6),0,dp(6)); root.addView(t); return t;
    }
    private Button addButton(String label, View.OnClickListener click){
        Button btn=new Button(this); btn.setText(label); btn.setTextSize(21);
        btn.setMinHeight(dp(68)); btn.setAllCaps(false);
        btn.setContentDescription(label);
        LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(-1,-2);
        lp.setMargins(0,dp(8),0,dp(8)); btn.setLayoutParams(lp);
        btn.setOnClickListener(click); root.addView(btn); return btn;
    }
    private EditText addField(String label,String value,int inputType){
        TextView t=addText(label,20,true);
        EditText e=new EditText(this); e.setText(value); e.setTextSize(21);
        e.setMinHeight(dp(64)); e.setInputType(inputType);
        e.setHint(label); e.setContentDescription(label);
        e.setId(View.generateViewId()); t.setLabelFor(e.getId());
        root.addView(e); addSpace(6); return e;
    }
    private String money(double v){ return String.format(new Locale("pt","BR"),"R$ %.2f",v); }
    private String monthName(int m){
        String[] names={"janeiro","fevereiro","março","abril","maio","junho","julho","agosto","setembro","outubro","novembro","dezembro"};
        return names[m];
    }
    private void announce(String s){ Toast.makeText(this,s,Toast.LENGTH_LONG).show(); }

    // ---------- screens ----------
    private void showHome(){
        setScreen(bizName());
        Calendar now=Calendar.getInstance();
        int m=now.get(Calendar.MONTH), y=now.get(Calendar.YEAR);
        double receive=0, received=0; int open=0;
        for(Invoice v:invoices) if(v.month==m&&v.year==y){
            if(v.paid) received+=v.value; else {receive+=v.value; open++;}
        }
        String summary="Resumo de "+monthName(m)+" de "+y+". A receber: "+money(receive)+
            ", em "+open+" faturas abertas. Já recebido: "+money(received)+
            ". Clientes cadastrados: "+clients.size()+".";
        addText(summary,21,false);
        addButton("Ouvir o resumo do mês", v->{
            if(tts!=null) tts.speak(summary,TextToSpeech.QUEUE_FLUSH,null,"resumo");
        });
        addButton("Cadastrar cliente", v->showClientForm(null));
        addButton("Meus clientes ("+clients.size()+")", v->showClients());
        addButton("Faturas deste mês", v->showInvoices());
        addButton("Gerar faturas deste mês para todos", v->generateAll());
        addButton("Ajustes: nome, Pix e valor padrão", v->showSettings());
    }

    private void showClients(){
        setScreen("Meus clientes");
        if(clients.isEmpty()) addText("Nenhum cliente cadastrado ainda. Toque em Cadastrar cliente.",21,false);
        for(Client c:clients){
            addButton(c.name+" — "+money(c.value)+" — vence dia "+c.dueDay, v->showClientForm(c));
        }
        addButton("Cadastrar cliente", v->showClientForm(null));
        addButton("Voltar para o início", v->showHome());
    }

    private void showClientForm(Client existing){
        setScreen(existing==null?"Cadastrar cliente":"Cliente: "+existing.name);
        EditText name=addField("Nome do cliente", existing==null?"":existing.name, InputType.TYPE_CLASS_TEXT);
        addButton("Escolher cliente da lista de contatos do celular", v->{
            pendingNameField=name;
            Intent pick=new Intent(Intent.ACTION_PICK, ContactsContract.CommonDataKinds.Phone.CONTENT_URI);
            try{ startActivityForResult(pick,PICK_CONTACT); }
            catch(Exception e){ announce("Não consegui abrir a lista de contatos."); }
        });
        EditText phone=addField("WhatsApp do cliente, com DDD, só números", existing==null?"":existing.phone, InputType.TYPE_CLASS_PHONE);
        EditText value=addField("Valor mensal em reais", existing==null?"":String.valueOf(existing.value),
            InputType.TYPE_CLASS_NUMBER|InputType.TYPE_NUMBER_FLAG_DECIMAL);
        pendingPhoneField=phone;
        EditText due=addField("Dia do vencimento, de 1 a 31", existing==null?"10":String.valueOf(existing.dueDay), InputType.TYPE_CLASS_NUMBER);
        addButton(existing==null?"Salvar cliente":"Salvar alterações", v->{
            String n=name.getText().toString().trim();
            String p=phone.getText().toString().replaceAll("[^0-9]","");
            if(n.isEmpty()){ announce("Escreva o nome do cliente."); name.requestFocus(); return; }
            if(p.length()<10){ announce("Escreva o WhatsApp com DDD, só números."); phone.requestFocus(); return; }
            double val; int d;
            try{ val=Double.parseDouble(value.getText().toString().replace(",",".")); }
            catch(Exception e){ announce("Valor inválido."); return; }
            try{ d=Integer.parseInt(due.getText().toString()); }catch(Exception e){ d=10; }
            if(d<1)d=1; if(d>31)d=31;
            if(existing==null){
                clients.add(new Client(System.currentTimeMillis(),n,p,val,d));
                announce("Cliente "+n+" cadastrado.");
            } else {
                existing.name=n; existing.phone=p; existing.value=val; existing.dueDay=d;
                announce("Cliente "+n+" atualizado.");
            }
            saveData(); showClients();
        });
        if(existing!=null){
            addButton("Gerar fatura deste mês para "+existing.name, v->{
                generateFor(existing); showInvoices();
            });
            addButton("Excluir cliente "+existing.name, v->{
                clients.remove(existing); saveData(); announce("Cliente excluído."); showClients();
            });
        }
        addButton("Voltar", v->showClients());
    }

    private boolean generateFor(Client c){
        Calendar now=Calendar.getInstance();
        int m=now.get(Calendar.MONTH), y=now.get(Calendar.YEAR);
        for(Invoice v:invoices) if(v.clientId==c.id&&v.month==m&&v.year==y) return false;
        invoices.add(new Invoice(System.currentTimeMillis()+c.id%1000,c.id,c.name,c.phone,c.value,c.dueDay,m,y,false));
        saveData(); return true;
    }
    private void generateAll(){
        if(clients.isEmpty()){ announce("Cadastre um cliente primeiro."); showClientForm(null); return; }
        int created=0; for(Client c:clients) if(generateFor(c)) created++;
        announce(created>0? created+" faturas geradas." : "As faturas deste mês já estavam geradas.");
        showInvoices();
    }

    private void showInvoices(){
        Calendar now=Calendar.getInstance();
        int m=now.get(Calendar.MONTH), y=now.get(Calendar.YEAR);
        setScreen("Faturas de "+monthName(m));
        ArrayList<Invoice> list=new ArrayList<>();
        for(Invoice v:invoices) if(v.month==m&&v.year==y) list.add(v);
        if(list.isEmpty()) addText("Nenhuma fatura gerada neste mês ainda.",21,false);
        for(Invoice v:list){
            String status=v.paid?"PAGA":"ABERTA";
            addButton(v.clientName+" — "+money(v.value)+" — vence dia "+v.dueDay+" — "+status,
                x->showInvoiceDetail(v));
        }
        addButton("Gerar faturas deste mês para todos", v->generateAll());
        addButton("Voltar para o início", v->showHome());
    }

    private String invoiceMessage(Invoice v){
        return "Olá, "+v.clientName+"! Tudo bem?\n\n"+
            "Aqui é da "+bizName()+". Sua fatura referente a "+monthName(v.month)+" de "+v.year+
            " está pronta.\n\nValor: "+money(v.value)+"\nVencimento: dia "+v.dueDay+"\n\n"+
            "Para pagar, use nossa chave Pix:\n"+pixKey()+"\n\n"+
            "Depois do pagamento, me envie o comprovante por aqui, por favor. Muito obrigado!";
    }

    private void showInvoiceDetail(Invoice v){
        setScreen("Fatura de "+v.clientName);
        addText("Valor: "+money(v.value)+"\nVencimento: dia "+v.dueDay+" de "+monthName(v.month)+
            "\nSituação: "+(v.paid?"PAGA":"ABERTA"),22,false);
        addText("Mensagem que será enviada:",20,true);
        addText(invoiceMessage(v),19,false);
        addButton("Enviar cobrança pelo WhatsApp para "+v.clientName, x->{
            String phone=v.phone;
            if(!phone.startsWith("55")) phone="55"+phone;
            String url="https://wa.me/"+phone+"?text="+Uri.encode(invoiceMessage(v));
            try{ startActivity(new Intent(Intent.ACTION_VIEW,Uri.parse(url))); }
            catch(Exception e){ announce("Não consegui abrir o WhatsApp."); }
        });
        addButton(v.paid?"Marcar como não paga":"Marcar como paga", x->{
            v.paid=!v.paid; saveData();
            announce(v.paid?"Fatura marcada como paga.":"Fatura marcada como aberta.");
            showInvoices();
        });
        addButton("Excluir esta fatura", x->{
            invoices.remove(v); saveData(); announce("Fatura excluída."); showInvoices();
        });
        addButton("Voltar para as faturas", x->showInvoices());
    }

    private void showSettings(){
        setScreen("Ajustes");
        EditText biz=addField("Nome da revenda", bizName(), InputType.TYPE_CLASS_TEXT);
        EditText pix=addField("Chave Pix", pixKey(), InputType.TYPE_CLASS_TEXT);
        EditText val=addField("Valor mensal padrão em reais", String.valueOf(defaultValue()),
            InputType.TYPE_CLASS_NUMBER|InputType.TYPE_NUMBER_FLAG_DECIMAL);
        addButton("Salvar ajustes", v->{
            prefs.edit()
                .putString("biz",biz.getText().toString().trim())
                .putString("pix",pix.getText().toString().trim())
                .putString("defaultValue",val.getText().toString().trim().replace(",","."))
                .apply();
            announce("Ajustes salvos."); showHome();
        });
        addButton("Voltar para o início", v->showHome());
    }
}
