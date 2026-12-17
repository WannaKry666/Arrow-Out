using System;
using System.Collections.Generic;
using System.Linq;

namespace ArrowOut.Core
{
    /// <summary>Settings for <see cref="LevelGenerator"/>. Field names match the form in the level editor.</summary>
    [Serializable]
    public class GeneratorSettings
    {
        public const int MinBoard = 2, MaxBoard = 20;

        // Layout
        public int width = 8;
        public int height = 10;
        public string shape = nameof(ShapeKind.Rectangle); // a ShapeKind name, or Custom/Current: use the mask below
        public string[] mask;              // custom shape when shape is Custom or Current
        public int arrowCount = 12;
        public int chain = 6;              // target longest blocking chain
        public int free = 4;               // target number of arrows free at start
        public int minLength = 3;          // cells per arrow
        public int maxLength = 10;
        public int minBends = 1;           // minimum bends per arrow
        public float fill = 0.7f;          // share of cells covered by arrows; 1 fills the board completely
        public float longShare = 0.7f;     // target share of long arrows (see ArrowLayout.LongLength)
        public float wrap = 0.3f;          // target share of arrows sitting inside the bend of another arrow

        // Run
        public int seed = 1;
        public int candidates = 4;
        public int iterations = 6000;      // attempts per candidate; same seed and iterations give the same result
        public float timeLimitSeconds = 10; // safety limit; if it is hit the result is no longer reproducible

        // Level values written to the file
        public string name = "Màn mới";
        public float secondsPerArrow = 7.5f;
        public int hearts = 3;

        /// <summary>Shape taken from a sample level, kept as-is in <see cref="mask"/>.</summary>
        public const string Custom = "Custom";

        /// <summary>Shape of the level being edited in the tool; the tool copies <see cref="mask"/> every time it draws the form.</summary>
        public const string Current = "Current";

        bool UsesMask => shape == Custom || shape == Current;

        /// <summary>Cells an arrow needs to count as long on this board.</summary>
        public int LongLength => ArrowLayout.LongLength(width, height);

        /// <summary>Number of long arrows the target asks for.</summary>
        public int LongTarget => (int)Math.Ceiling(longShare * arrowCount - 0.001f);

        /// <summary>100% fill: every cell of the board shape holds an arrow.</summary>
        public bool FillsBoard => fill >= 0.9995f;

        public GeneratorSettings Clone()
        {
            var copy = (GeneratorSettings)MemberwiseClone();
            copy.mask = (string[])mask?.Clone();
            return copy;
        }

        /// <summary>The board shape to generate. Unknown preset names count as a rectangle.</summary>
        public BoardShape Shape()
        {
            if (UsesMask) return BoardShape.FromMask(mask, width, height);
            return Enum.TryParse(shape, out ShapeKind kind)
                ? BoardShape.Preset(kind, width, height)
                : BoardShape.Full(width, height);
        }

        /// <summary>Problems that prevent generating a level. Empty means usable. Each starts with the field name so the form highlights the right field.</summary>
        public List<string> Problems()
        {
            var p = new List<string>();
            if (width < MinBoard || width > MaxBoard) p.Add($"width: rộng phải từ {MinBoard} tới {MaxBoard}.");
            if (height < MinBoard || height > MaxBoard) p.Add($"height: cao phải từ {MinBoard} tới {MaxBoard}.");
            int cells = width * height;
            if (p.Count == 0)
            {
                if (UsesMask && mask != null && mask.Length > 0)
                {
                    List<string> bad = BoardShape.MaskProblems(new LevelData { width = width, height = height, mask = mask });
                    if (bad.Count > 0) p.Add("shape: hình riêng không khớp bảng " + width + "x" + height + ": " + bad[0]);
                }
                cells = Shape().Count;
                if (cells < 2) p.Add($"shape: hình này trên bảng {width}x{height} chỉ còn {cells} ô, hãy tăng kích thước.");
            }
            if (minLength < 2) p.Add("minLength: mũi tên ngắn nhất phải có ít nhất 2 ô.");
            if (maxLength < minLength) p.Add("maxLength: dài nhất phải lớn hơn hoặc bằng ngắn nhất.");
            if (minBends < 0) p.Add("minBends: số khúc gấp không được âm.");
            else if (minBends > Math.Max(0, maxLength - 2)) p.Add($"minBends: mũi tên dài {maxLength} ô gấp được tối đa {Math.Max(0, maxLength - 2)} lần.");
            if (arrowCount < 1) p.Add("arrowCount: cần ít nhất 1 mũi tên.");
            else if (arrowCount * minLength > cells) p.Add($"arrowCount: {arrowCount} mũi tên dài ít nhất {minLength} ô không vừa {cells} ô của bảng.");
            else if (FillsBoard && arrowCount * maxLength < cells) p.Add($"arrowCount: {arrowCount} mũi tên dài tối đa {maxLength} ô không phủ kín được {cells} ô của bảng.");
            if (chain < 1 || chain > Math.Max(1, arrowCount)) p.Add("chain: chuỗi chặn phải từ 1 tới số mũi tên.");
            if (free < 1 || free > Math.Max(1, arrowCount)) p.Add("free: số đi được ngay phải từ 1 tới số mũi tên.");
            // Round 1 has exactly 'free' arrows, every later round needs at least one arrow.
            else if (chain >= 1 && free + chain - 1 > arrowCount) p.Add($"free: {free} đi được ngay và chuỗi {chain} cần ít nhất {free + chain - 1} mũi tên.");
            if (chain == 1 && free != arrowCount && arrowCount >= 1) p.Add("chain: chuỗi 1 nghĩa là mọi mũi tên đi được ngay, nên free phải bằng số mũi tên.");
            if (chain > 1 && free == arrowCount) p.Add("free: mọi mũi tên đi được ngay thì chuỗi chặn chỉ là 1.");
            if (fill < 0.1f || fill > 1f) p.Add("fill: độ kín bảng phải từ 10% tới 100%.");
            if (longShare < 0f || longShare > 1f) p.Add("longShare: tỉ lệ mũi dài phải từ 0% tới 100%.");
            else if (longShare > 0 && maxLength < LongLength)
                p.Add($"maxLength: bảng {width}x{height} tính mũi dài từ {LongLength} ô, nên dài nhất phải từ {LongLength} ô trở lên.");
            else if (arrowCount >= 1 && arrowCount * minLength <= cells)
            {
                int longCells = LongTarget * Math.Max(minLength, LongLength) + (arrowCount - LongTarget) * minLength;
                if (longCells > cells) p.Add($"longShare: {LongTarget} mũi dài từ {LongLength} ô không vừa {cells} ô của bảng; giảm tỉ lệ hoặc số mũi tên.");
            }
            if (wrap < 0f || wrap > 1f) p.Add("wrap: tỉ lệ mũi bị bao phải từ 0% tới 100%.");
            if (candidates < 1) p.Add("candidates: cần ít nhất 1 phương án.");
            if (iterations < 100) p.Add("iterations: cần ít nhất 100 bước thử.");
            if (secondsPerArrow <= 0) p.Add("secondsPerArrow: phải lớn hơn 0.");
            if (hearts < 1) p.Add("hearts: cần ít nhất 1 tim.");
            return p;
        }

        /// <summary>"Like this level" preset: copies size, difficulty metrics and arrow shapes from a valid level.</summary>
        public static GeneratorSettings FromLevel(LevelData level)
        {
            LevelReport r = LevelValidator.Validate(level);
            if (!r.IsValid) throw new ArgumentException("Màn mẫu phải hợp lệ: " + string.Join(" ", r.Errors));

            List<int> lengths = level.arrows.Select(a => a.path.Length + 1).ToList();
            List<int> bends = level.arrows.Select(a => Bends(a.path)).ToList();
            LayoutLook look = ArrowLayout.Measure(level);
            return new GeneratorSettings
            {
                width = level.width,
                height = level.height,
                shape = level.mask == null || level.mask.Length == 0 ? nameof(ShapeKind.Rectangle) : Custom,
                mask = level.mask == null || level.mask.Length == 0 ? null : (string[])level.mask.Clone(),
                arrowCount = r.ArrowCount,
                chain = r.LongestChain,
                free = r.InitiallyFree,
                minLength = lengths.Min(),
                maxLength = lengths.Max(),
                minBends = bends.Min(),
                fill = (float)lengths.Sum() / BoardShape.Of(level).Count,
                longShare = Floor5(look.LongShare),
                wrap = Floor5(look.WrapShare),
                name = level.name,
                secondsPerArrow = level.timeLimit / r.ArrowCount,
                hearts = level.hearts,
            };
        }

        // Rounded down to 5% so a "like this level" target is never above what the level itself has.
        static float Floor5(float share) => (float)Math.Floor(share * 20 + 0.0001) / 20;

        /// <summary>Number of direction changes in a path.</summary>
        public static int Bends(string path)
        {
            int n = 0;
            for (int i = 1; i < (path?.Length ?? 0); i++)
                if (path[i] != path[i - 1]) n++;
            return n;
        }
    }
}
