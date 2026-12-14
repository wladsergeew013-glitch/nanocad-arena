using System.Diagnostics;
namespace CadDustLab;

internal static class Dialog
{
#if LINUX
    private static string? Show(params string[] args)
    {
        var info=new ProcessStartInfo("zenity"){UseShellExecute=false,RedirectStandardOutput=true};
        foreach(var arg in args)info.ArgumentList.Add(arg);
        info.ArgumentList.Add("--no-markup");
        info.ArgumentList.Add("--width=550");
        using var p=Process.Start(info)!;
        string result=p.StandardOutput.ReadToEnd().Trim();
        p.WaitForExit();
        return p.ExitCode==0?result:null;
    }
    internal static void Copy(string value)=>Show("--entry","--title=Перехват",
        "--text=Скопируйте код устройства с помощью Ctrl+C","--entry-text="+value);
    internal static void Info(string text)=>Show("--info","--title=Перехват","--text="+text);
    internal static string? Ask(string label)=>Show("--entry","--title=Перехват","--text="+label);
    internal static int Pick(string title,string text,params string[] items)
    {
        string? value=Show(["--list","--title="+title,"--text="+text,"--height=455",
            "--column=Действие","--ok-label=Выбрать","--cancel-label=Закрыть",..items]);
        return Array.IndexOf(items,value);
    }
#elif STANDALONE
    internal static void Copy(string value)=>Clipboard.SetText(value);
    internal static void Info(string text)=>MessageBox.Show(text,"Перехват",MessageBoxButtons.OK,MessageBoxIcon.Information);
    private static Form Panel(string title,string text)
    {
        var form=new Form{Text=title,StartPosition=FormStartPosition.CenterScreen,
            FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,
            AutoScaleMode=AutoScaleMode.Font,ClientSize=new Size(525,440),Font=SystemFonts.MessageBoxFont};
        form.Controls.Add(new Label{Text=text,Left=20,Top=16,Width=485,Height=148,UseMnemonic=false});
        return form;
    }
    internal static string? Ask(string label)
    {
        using var form=Panel("Перехват",label);
        form.ClientSize=new Size(525,148);
        var input=new TextBox{Left=20,Top=52,Width=485,MaxLength=512};
        var ok=new Button{Text="Применить",Left=365,Top=95,Width=140,Height=32,DialogResult=DialogResult.OK};
        form.Controls.Add(input);form.Controls.Add(ok);input.BringToFront();ok.BringToFront();
        form.AcceptButton=ok;
        return form.ShowDialog()==DialogResult.OK?input.Text:null;
    }
    internal static int Pick(string title,string text,params string[] items)
    {
        using var form=Panel(title,text);
        form.ClientSize=new Size(525,180+items.Length*45);
        int selected=-1;
        for(int i=0;i<items.Length;i++)
        {
            int index=i;
            var button=new Button{Text=items[i],Left=20,Top=162+i*45,Width=485,Height=38};
            button.Click+=(_,_)=>{selected=index;form.Close();};
            form.Controls.Add(button);
        }
        form.ShowDialog();
        return selected;
    }
#endif
}
