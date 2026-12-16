using System;

namespace ArrowOut.Core
{
    // Khớp 1-1 với file JSON của màn chơi. Tên trường là tên khóa trong JSON.

    [Serializable]
    public class LevelData
    {
        public string name = "";
        public int width;
        public int height;
        public float timeLimit;
        public int hints;
        public int hearts = 3;
        public string tip = "";  // lời nhắc hiện trên bảng, có thể bỏ trống
        public bool guide;       // bàn tay chỉ vào vài mũi tên đầu
        public ArrowData[] arrows = Array.Empty<ArrowData>();
        public LinkData[] links = Array.Empty<LinkData>();
        public CornerData[] corners = Array.Empty<CornerData>();
        public PipeData[] pipes = Array.Empty<PipeData>();
    }

    [Serializable]
    public class ArrowData
    {
        public string id;
        public int x;        // ô đuôi
        public int y;
        public string path;  // các bước từ đuôi tới đầu: U, D, L, R
        public string color;
    }

    [Serializable]
    public class LinkData
    {
        public string a;
        public string b;
    }

    [Serializable]
    public class CornerData
    {
        public int x;
        public int y;
        public string open;  // hai cạnh mở vuông góc, ví dụ "LU"
    }

    [Serializable]
    public class PipeData
    {
        public int x;        // ô miệng thứ nhất
        public int y;
        public string path;  // các bước tới miệng thứ hai
    }
}
