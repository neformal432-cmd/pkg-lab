using System.Globalization;
namespace Lab6;

// One painted table avoids 16 nested control layouts for every mouse update.
public sealed class MatrixDisplay : Control
{
    readonly string[,] cells = new string[4,4];
    Mat? current;
    int revision=-1;
    public MatrixDisplay()
    {
        DoubleBuffered=true;ResizeRedraw=true;
        AccessibleName="Матрица моделирования 4×4";
        SetMatrix(Mat.Identity());
    }
    public void SetMatrix(Mat value)
    {
        if(ReferenceEquals(current,value)&&revision==value.Revision)return;
        current=value;revision=value.Revision;
        for(int r=0;r<4;r++)for(int c=0;c<4;c++)cells[r,c]=value[r,c].ToString("G5",CultureInfo.InvariantCulture);
        AccessibleDescription=string.Join("; ",Enumerable.Range(0,4).Select(r=>string.Join(" ",Enumerable.Range(0,4).Select(c=>cells[r,c]))));
        Invalidate();
    }
    public string CellText(int row,int column)=>cells[row,column];
    public Rectangle CellBounds(int row,int column)
    {
        int header=Math.Max(22,Font.Height+5);
        int x=column*Width/4,y=header+row*(Height-header)/4;
        return new(x+1,y+1,(column+1)*Width/4-x-2,header+(row+1)*(Height-header)/4-y-2);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);e.Graphics.Clear(MainForm.PanelColor);
        using var title=new SolidBrush(MainForm.Accent);
        e.Graphics.DrawString("Матрица M · столбцы · Mнов = A · M",Font,title,2,0);
        using var background=new SolidBrush(MainForm.Background);
        using var foreground=new SolidBrush(MainForm.TextColor);
        using var font=new Font("Consolas",9);
        using var format=new StringFormat{Alignment=StringAlignment.Far,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter};
        for(int r=0;r<4;r++)for(int c=0;c<4;c++)
        {
            var bounds=CellBounds(r,c);if(bounds.Width<1||bounds.Height<1)continue;
            e.Graphics.FillRectangle(background,bounds);e.Graphics.DrawString(cells[r,c],font,foreground,bounds,format);
        }
    }
}
