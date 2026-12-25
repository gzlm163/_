using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;

namespace WpfApp1209afvd
{
    public partial class Lab8Window : Window
    {
        private Func<double, double, double> function;

        private double intervalMin = -5;
        private double intervalMax = 5;

        private const int GraphSteps = 80;
        private const int InitialYDivisions = 1000;
        private const int MaxIterations = 1000000;
        private const int MaxCalculationTime = 10000;

        private double minimumX = double.NaN;
        private double minimumY = double.NaN;
        private double minimumZ = double.NaN;

        public Lab8Window()
        {
            InitializeComponent();

            GraphViewport.Camera = new PerspectiveCamera(
                new Point3D(14, -18, 14),
                new Vector3D(-14, 18, -10),
                new Vector3D(0, 0, 1),
                45);
        }

        private void CalculateMenu_Click(object sender, RoutedEventArgs e)
        {
            CalculateMinimum();
        }

        private void DrawMenu_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                function = ExpressionParser.Compile(FunctionBox.Text);
                ReadInterval();

                minimumX = double.NaN;
                minimumY = double.NaN;
                minimumZ = double.NaN;

                DrawGraph();
                StatusText.Text = "График построен.";
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void ClearMenu_Click(object sender, RoutedEventArgs e)
        {
            FunctionBox.Clear();
            X0Box.Clear();
            StepBox.Clear();
            PrecisionBox.Clear();

            IntervalMinBox.Text = "-5";
            IntervalMaxBox.Text = "5";

            ResultText.Text = "Результат пока не рассчитан.";
            StatusText.Text = "";

            minimumX = double.NaN;
            minimumY = double.NaN;
            minimumZ = double.NaN;

            function = null;

            GraphViewport.Children.Clear();
            GraphViewport.Children.Add(new DefaultLights());
        }

        private void ExitMenu_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void ShowError(string message)
        {
            MessageBox.Show(
                message,
                "Ошибка",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        private void CalculateMinimum()
        {
            try
            {
                function = ExpressionParser.Compile(FunctionBox.Text);
                ReadInterval();

                double x = ParseNumber(X0Box.Text);
                double step = ParseNumber(StepBox.Text);

                int precision;

                if (!int.TryParse(PrecisionBox.Text.Trim(), out precision))
                    throw new Exception(
                        "Введите целое количество знаков после запятой.");

                if (precision < 0 || precision > 10)
                    throw new Exception(
                        "Количество знаков после запятой должно быть от 0 до 10.");

                double tolerance = Math.Pow(10, -precision);

                if (x < intervalMin || x > intervalMax)
                    throw new Exception(
                        "Начальная координата X должна находиться внутри заданного интервала.");

                if (step <= 0)
                    throw new Exception("Начальный шаг должен быть больше нуля.");

                Stopwatch stopwatch = Stopwatch.StartNew();

                double y = FindInitialY(x);
                double currentValue = SafeEvaluate(x, y);

                if (double.IsInfinity(currentValue))
                    throw new Exception(
                        "Функция не определена в начальной точке.");

                double initialX = x;
                double initialY = y;

                int iteration = 0;

                while (step > tolerance &&
                       iteration < MaxIterations &&
                       stopwatch.ElapsedMilliseconds < MaxCalculationTime)
                {
                    iteration++;

                    bool improved = false;

                    double leftX = x - step;
                    double rightX = x + step;

                    double leftValue = leftX >= intervalMin
                        ? SafeEvaluate(leftX, y)
                        : double.PositiveInfinity;

                    double rightValue = rightX <= intervalMax
                        ? SafeEvaluate(rightX, y)
                        : double.PositiveInfinity;

                    if (leftValue < currentValue &&
                        leftValue <= rightValue)
                    {
                        x = leftX;
                        currentValue = leftValue;
                        improved = true;
                    }
                    else if (rightValue < currentValue)
                    {
                        x = rightX;
                        currentValue = rightValue;
                        improved = true;
                    }

                    double lowerY = y - step;
                    double upperY = y + step;

                    double lowerValue = lowerY >= intervalMin
                        ? SafeEvaluate(x, lowerY)
                        : double.PositiveInfinity;

                    double upperValue = upperY <= intervalMax
                        ? SafeEvaluate(x, upperY)
                        : double.PositiveInfinity;

                    if (lowerValue < currentValue &&
                        lowerValue <= upperValue)
                    {
                        y = lowerY;
                        currentValue = lowerValue;
                        improved = true;
                    }
                    else if (upperValue < currentValue)
                    {
                        y = upperY;
                        currentValue = upperValue;
                        improved = true;
                    }

                    if (!improved)
                        step /= 2.0;
                }

                stopwatch.Stop();

                minimumX = x;
                minimumY = y;
                minimumZ = SafeEvaluate(x, y);

                string format = "F" + precision;

                ResultText.Text =
                    "Начальная точка:\n" +
                    "X₀ = " + initialX.ToString(format) + "\n" +
                    "Y₀ = " + initialY.ToString(format) + "\n\n" +
                    "Найденный минимум:\n" +
                    "X = " + minimumX.ToString(format) + "\n" +
                    "Y = " + minimumY.ToString(format) + "\n" +
                    "Z = " + minimumZ.ToString(format);

                if (step <= tolerance)
                {
                    StatusText.Text = "Расчёт успешно завершён.";
                }
                else if (stopwatch.ElapsedMilliseconds >= MaxCalculationTime)
                {
                    StatusText.Text =
                        "Превышено максимальное время расчёта (10 секунд).";
                }
                else
                {
                    StatusText.Text =
                        "Превышено максимальное количество итераций.";
                }

                DrawGraph();
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void ReadInterval()
        {
            double min = ParseNumber(IntervalMinBox.Text);
            double max = ParseNumber(IntervalMaxBox.Text);

            if (min >= max)
                throw new Exception(
                    "Левая граница интервала должна быть меньше правой.");

            double width = max - min;

            if (double.IsNaN(width) || double.IsInfinity(width))
                throw new Exception("Слишком большая ширина интервала.");

            intervalMin = min;
            intervalMax = max;
        }

        private double FindInitialY(double x)
        {
            double bestY = double.NaN;
            double bestValue = double.PositiveInfinity;

            double searchStep =
                (intervalMax - intervalMin) / InitialYDivisions;

            for (int i = 0; i <= InitialYDivisions; i++)
            {
                double y = intervalMin + i * searchStep;
                double value = SafeEvaluate(x, y);

                if (value < bestValue)
                {
                    bestValue = value;
                    bestY = y;
                }
            }

            if (double.IsInfinity(bestValue) || double.IsNaN(bestY))
                throw new Exception(
                    "Не удалось подобрать начальное значение Y. Проверьте функцию, X и интервал.");

            return bestY;
        }

        private double ParseNumber(string text)
        {
            double value;

            text = text.Trim().Replace(',', '.');

            if (!double.TryParse(
                text,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out value))
            {
                throw new Exception(
                    "Проверь правильность введённых чисел.");
            }

            if (double.IsNaN(value) || double.IsInfinity(value))
                throw new Exception("Число должно быть конечным.");

            return value;
        }

        private double SafeEvaluate(double x, double y)
        {
            double value = function(x, y);

            if (double.IsNaN(value) || double.IsInfinity(value))
                return double.PositiveInfinity;

            return value;
        }

        private Vector3D GetSurfaceNormal(
            double x,
            double y,
            double zScale)
        {
            double h = (intervalMax - intervalMin) / GraphSteps * 0.1;
            h = Math.Max(h, 1e-7);

            double xLeft = Math.Max(intervalMin, x - h);
            double xRight = Math.Min(intervalMax, x + h);
            double yLeft = Math.Max(intervalMin, y - h);
            double yRight = Math.Min(intervalMax, y + h);

            if (xRight <= xLeft || yRight <= yLeft)
                return new Vector3D(0, 0, 1);

            double zXLeft = SafeEvaluate(xLeft, y);
            double zXRight = SafeEvaluate(xRight, y);
            double zYLeft = SafeEvaluate(x, yLeft);
            double zYRight = SafeEvaluate(x, yRight);

            if (double.IsInfinity(zXLeft) ||
                double.IsInfinity(zXRight) ||
                double.IsInfinity(zYLeft) ||
                double.IsInfinity(zYRight))
                return new Vector3D(0, 0, 1);

            double dzdx =
                (zXRight - zXLeft) / (xRight - xLeft) * zScale;

            double dzdy =
                (zYRight - zYLeft) / (yRight - yLeft) * zScale;

            if (double.IsNaN(dzdx) || double.IsInfinity(dzdx) ||
                double.IsNaN(dzdy) || double.IsInfinity(dzdy))
                return new Vector3D(0, 0, 1);

            double normalScale = Math.Max(
                1.0,
                Math.Max(Math.Abs(dzdx), Math.Abs(dzdy)));

            Vector3D normal = new Vector3D(
                -dzdx / normalScale,
                -dzdy / normalScale,
                1.0 / normalScale);

            if (normal.Length > 0)
                normal.Normalize();

            if (normal.Z < 0)
                normal = -normal;

            return normal;
        }

        private void DrawGraph()
        {
            if (function == null)
                throw new Exception("Введите функцию.");

            GraphViewport.Children.Clear();
            GraphViewport.Children.Add(new DefaultLights());

            int count = GraphSteps + 1;

            Point3D[,] points = new Point3D[count, count];
            double[,] values = new double[count, count];
            bool[,] valid = new bool[count, count];

            double[] absoluteValues = new double[count * count];
            int valueCount = 0;

            for (int i = 0; i < count; i++)
            {
                double x = intervalMin +
                    (intervalMax - intervalMin) * i / GraphSteps;

                for (int j = 0; j < count; j++)
                {
                    double y = intervalMin +
                        (intervalMax - intervalMin) * j / GraphSteps;

                    double z = SafeEvaluate(x, y);

                    if (double.IsInfinity(z) || double.IsNaN(z))
                        continue;

                    values[i, j] = z;
                    absoluteValues[valueCount] = Math.Abs(z);
                    valueCount++;
                }
            }

            if (valueCount == 0)
                throw new Exception(
                    "Не удалось построить график функции.");

            Array.Sort(absoluteValues, 0, valueCount);

            int percentileIndex = Math.Min(
                valueCount - 1,
                (int)(valueCount * 0.95));

            double zLimit = absoluteValues[percentileIndex];

            if (zLimit < 0.000001)
                zLimit = 1.0;

            double zScale = 5.0 / zLimit;

            double zMin = double.PositiveInfinity;
            double zMax = double.NegativeInfinity;

            double sampledMinZ = double.PositiveInfinity;
            double sampledMinX = double.NaN;
            double sampledMinY = double.NaN;

            for (int i = 0; i < count; i++)
            {
                double x = intervalMin +
                    (intervalMax - intervalMin) * i / GraphSteps;

                for (int j = 0; j < count; j++)
                {
                    double y = intervalMin +
                        (intervalMax - intervalMin) * j / GraphSteps;

                    double z = values[i, j];

                    if (double.IsInfinity(z) ||
                        double.IsNaN(z) ||
                        Math.Abs(z) > zLimit)
                        continue;

                    points[i, j] = new Point3D(x, y, z * zScale);
                    valid[i, j] = true;

                    zMin = Math.Min(zMin, z);
                    zMax = Math.Max(zMax, z);

                    if (z < sampledMinZ)
                    {
                        sampledMinZ = z;
                        sampledMinX = x;
                        sampledMinY = y;
                    }
                }
            }

            if (double.IsInfinity(zMin))
                throw new Exception(
                    "Не удалось построить поверхность в выбранном интервале.");

            MeshGeometry3D mesh = new MeshGeometry3D();

            for (int i = 0; i < count; i++)
            {
                for (int j = 0; j < count; j++)
                {
                    if (valid[i, j])
                    {
                        mesh.Positions.Add(points[i, j]);
                    }
                    else
                    {
                        mesh.Positions.Add(new Point3D(0, 0, 0));
                    }
                }
            }

            for (int i = 0; i < GraphSteps; i++)
            {
                for (int j = 0; j < GraphSteps; j++)
                {
                    int a = i * count + j;
                    int b = (i + 1) * count + j;
                    int c = i * count + j + 1;
                    int d = (i + 1) * count + j + 1;

                    if (!valid[i, j] ||
                        !valid[i + 1, j] ||
                        !valid[i, j + 1] ||
                        !valid[i + 1, j + 1])
                        continue;

                    double minCellZ = Math.Min(
                        Math.Min(values[i, j], values[i + 1, j]),
                        Math.Min(values[i, j + 1], values[i + 1, j + 1]));

                    double maxCellZ = Math.Max(
                        Math.Max(values[i, j], values[i + 1, j]),
                        Math.Max(values[i, j + 1], values[i + 1, j + 1]));

                    if (maxCellZ - minCellZ > zLimit)
                        continue;

                    mesh.TriangleIndices.Add(a);
                    mesh.TriangleIndices.Add(b);
                    mesh.TriangleIndices.Add(c);

                    mesh.TriangleIndices.Add(b);
                    mesh.TriangleIndices.Add(d);
                    mesh.TriangleIndices.Add(c);
                }
            }

            if (mesh.TriangleIndices.Count == 0)
                throw new Exception(
                    "Не удалось построить поверхность. Проверьте интервал и функцию.");

            Vector3D[] normals = new Vector3D[mesh.Positions.Count];

            for (int i = 0; i < mesh.TriangleIndices.Count; i += 3)
            {
                int a = mesh.TriangleIndices[i];
                int b = mesh.TriangleIndices[i + 1];
                int c = mesh.TriangleIndices[i + 2];

                Vector3D normal = Vector3D.CrossProduct(
                    mesh.Positions[b] - mesh.Positions[a],
                    mesh.Positions[c] - mesh.Positions[a]);

                normals[a] += normal;
                normals[b] += normal;
                normals[c] += normal;
            }

            mesh.Normals = new Vector3DCollection();

            foreach (Vector3D normal in normals)
            {
                Vector3D n = normal;

                if (n.Length > 0)
                    n.Normalize();

                mesh.Normals.Add(n);
            }

            Color surfaceColor = Color.FromRgb(255, 132, 163);

            MaterialGroup surfaceMaterial = new MaterialGroup();

            surfaceMaterial.Children.Add(
                new DiffuseMaterial(
                    new SolidColorBrush(surfaceColor)));

            surfaceMaterial.Children.Add(
                new EmissiveMaterial(
                    new SolidColorBrush(
                        Color.FromArgb(145, 255, 105, 145))));

            surfaceMaterial.Children.Add(
                new SpecularMaterial(
                    new SolidColorBrush(
                        Color.FromArgb(85, 255, 255, 255)),
                    30));

            GeometryModel3D surface = new GeometryModel3D
            {
                Geometry = mesh,
                Material = surfaceMaterial,
                BackMaterial = surfaceMaterial
            };

            GraphViewport.Children.Add(
                new ModelVisual3D { Content = surface });

            double axisOriginX =
                intervalMin <= 0 && intervalMax >= 0
                    ? 0
                    : Math.Abs(intervalMin) < Math.Abs(intervalMax)
                        ? intervalMin
                        : intervalMax;

            double axisOriginY = axisOriginX;

            AddAxis(
                new Point3D(intervalMin, axisOriginY, 0),
                new Point3D(intervalMax, axisOriginY, 0),
                Color.FromRgb(194, 55, 98),
                "X");

            AddAxis(
                new Point3D(axisOriginX, intervalMin, 0),
                new Point3D(axisOriginX, intervalMax, 0),
                Color.FromRgb(225, 83, 125),
                "Y");

            AddAxis(
                new Point3D(axisOriginX, axisOriginY, -6),
                new Point3D(axisOriginX, axisOriginY, 6),
                Color.FromRgb(147, 42, 79),
                "Z");

            double markerX;
            double markerY;
            double markerZ;

            bool hasCalculatedMinimum =
                !double.IsNaN(minimumX) &&
                !double.IsNaN(minimumY) &&
                !double.IsNaN(minimumZ) &&
                !double.IsInfinity(minimumX) &&
                !double.IsInfinity(minimumY) &&
                !double.IsInfinity(minimumZ);

            if (hasCalculatedMinimum)
            {
                markerX = minimumX;
                markerY = minimumY;
                markerZ = minimumZ;
            }
            else
            {
                markerX = sampledMinX;
                markerY = sampledMinY;
                markerZ = sampledMinZ;
            }

            if (!double.IsNaN(markerX) &&
                !double.IsNaN(markerY) &&
                !double.IsNaN(markerZ) &&
                !double.IsInfinity(markerZ) &&
                Math.Abs(markerZ) <= zLimit)
            {
                Point3D surfacePoint = new Point3D(
                    markerX,
                    markerY,
                    markerZ * zScale);

                Vector3D normal = GetSurfaceNormal(
                    markerX,
                    markerY,
                    zScale);

                double markerRadius = Math.Max(
                    0.06,
                    Math.Min(0.28, (intervalMax - intervalMin) * 0.025));

                Point3D markerCenter =
                    surfacePoint + normal * (markerRadius * 0.9);

                SphereVisual3D marker = new SphereVisual3D
                {
                    Center = markerCenter,
                    Radius = markerRadius,
                    Fill = new SolidColorBrush(
                        Color.FromRgb(235, 0, 90)),
                    ThetaDiv = 40,
                    PhiDiv = 32
                };

                GraphViewport.Children.Add(marker);
            }

            GraphViewport.ZoomExtents();
        }

        private void AddAxis(
            Point3D start,
            Point3D end,
            Color color,
            string label)
        {
            LinesVisual3D axis = new LinesVisual3D
            {
                Points = new Point3DCollection { start, end },
                Color = color,
                Thickness = 2.5
            };

            GraphViewport.Children.Add(axis);

            Vector3D direction = end - start;

            if (direction.Length > 0)
                direction.Normalize();

            Point3D labelPosition = end + direction * 0.7;

            TextVisual3D text = new TextVisual3D
            {
                Text = label,
                Position = labelPosition,
                Height = 0.5,
                Foreground = new SolidColorBrush(color)
            };

            GraphViewport.Children.Add(text);
        }
    }

    public class ExpressionParser
    {
        private string expression;
        private int position;
        private double xValue;
        private double yValue;

        private ExpressionParser(string expression)
        {
            this.expression = expression
                .Replace(',', '.')
                .Replace(" ", "")
                .ToLowerInvariant();
        }

        public static Func<double, double, double> Compile(
            string expression)
        {
            if (string.IsNullOrWhiteSpace(expression))
                throw new Exception("Введите функцию.");

            return (x, y) =>
            {
                ExpressionParser parser =
                    new ExpressionParser(expression);

                parser.xValue = x;
                parser.yValue = y;

                double result = parser.ParseExpression();

                if (parser.position != parser.expression.Length)
                    throw new Exception(
                        "Ошибка в выражении функции.");

                return result;
            };
        }

        private double ParseExpression()
        {
            double value = ParseTerm();

            while (true)
            {
                if (Match('+'))
                    value += ParseTerm();
                else if (Match('-'))
                    value -= ParseTerm();
                else
                    break;
            }

            return value;
        }

        private double ParseTerm()
        {
            double value = ParsePower();

            while (true)
            {
                if (Match('/'))
                {
                    value /= ParsePower();
                }
                else if (position < expression.Length &&
                         expression[position] == '*' &&
                         !(position + 1 < expression.Length &&
                           expression[position + 1] == '*'))
                {
                    position++;
                    value *= ParsePower();
                }
                else
                {
                    break;
                }
            }

            return value;
        }

        private double ParsePower()
        {
            double value = ParseUnary();

            if (Match("**"))
                value = Math.Pow(value, ParsePower());
            else if (Match('^'))
                value = Math.Pow(value, ParsePower());

            return value;
        }

        private double ParseUnary()
        {
            if (Match('+'))
                return ParseUnary();

            if (Match('-'))
                return -ParseUnary();

            return ParsePrimary();
        }

        private double ParsePrimary()
        {
            if (Match('('))
            {
                double value = ParseExpression();

                if (!Match(')'))
                    throw new Exception(
                        "Не хватает закрывающей скобки.");

                return value;
            }

            if (position < expression.Length &&
                (char.IsDigit(expression[position]) ||
                 expression[position] == '.'))
            {
                return ParseNumber();
            }

            string name = ParseName();

            if (name == "x") return xValue;
            if (name == "y") return yValue;
            if (name == "pi") return Math.PI;
            if (name == "e") return Math.E;

            if (!Match('('))
                throw new Exception(
                    "Неизвестная переменная или функция: " + name);

            double argument = ParseExpression();

            if (!Match(')'))
                throw new Exception(
                    "Не хватает закрывающей скобки.");

            switch (name)
            {
                case "sin": return Math.Sin(argument);
                case "cos": return Math.Cos(argument);
                case "tan": return Math.Tan(argument);
                case "sqrt": return Math.Sqrt(argument);
                case "abs": return Math.Abs(argument);
                case "exp": return Math.Exp(argument);
                case "ln": return Math.Log(argument);
                case "log": return Math.Log10(argument);
                default:
                    throw new Exception(
                        "Неизвестная функция: " + name);
            }
        }

        private double ParseNumber()
        {
            int start = position;

            while (position < expression.Length &&
                   (char.IsDigit(expression[position]) ||
                    expression[position] == '.'))
            {
                position++;
            }

            double value;

            if (!double.TryParse(
                expression.Substring(start, position - start),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out value))
            {
                throw new Exception("Ошибка числа.");
            }

            return value;
        }

        private string ParseName()
        {
            int start = position;

            while (position < expression.Length &&
                   char.IsLetter(expression[position]))
            {
                position++;
            }

            if (start == position)
                throw new Exception(
                    "Ошибка в математическом выражении.");

            return expression.Substring(start, position - start);
        }

        private bool Match(string symbol)
        {
            if (position + symbol.Length > expression.Length)
                return false;

            if (string.Compare(
                expression,
                position,
                symbol,
                0,
                symbol.Length,
                StringComparison.Ordinal) == 0)
            {
                position += symbol.Length;
                return true;
            }

            return false;
        }

        private bool Match(char symbol)
        {
            if (position < expression.Length &&
                expression[position] == symbol)
            {
                position++;
                return true;
            }

            return false;
        }
    }
}
