using System;
using System.Collections;
using System.Windows.Forms;

public class ListViewItemComparer : IComparer
{
    private int col;
    private SortOrder order;

    public ListViewItemComparer()
    {
        col = 0;
        order = SortOrder.Ascending;
    }

    public ListViewItemComparer(int column, SortOrder order)
    {
        col = column;
        this.order = order;
    }

    public int Compare(object x, object y)
    {
        int returnVal;
        string textX = ((ListViewItem)x).SubItems[col].Text;
        string textY = ((ListViewItem)y).SubItems[col].Text;

        // 숫자 비교 시도
        if (int.TryParse(textX, out int intX) && int.TryParse(textY, out int intY))
        {
            returnVal = intX.CompareTo(intY);
        }
        else
        {
            returnVal = String.Compare(textX, textY);
        }

        if (order == SortOrder.Descending)
        {
            returnVal *= -1;
        }

        return returnVal;
    }
}