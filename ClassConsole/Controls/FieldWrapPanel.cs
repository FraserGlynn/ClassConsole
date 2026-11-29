using Avalonia;
using Avalonia.Controls;
using System;
using System.Collections.Generic;

namespace ClassConsole.Controls
{
    /// <summary>
    /// Wraps chips like a WrapPanel, but the last child (the text box) fills the rest of its line. It only needs its
    /// MinWidth to fit, so its placeholder trims rather than pushing it onto a new line.
    /// </summary>
    public class FieldWrapPanel : Panel
    {
        public static readonly StyledProperty<double> ItemSpacingProperty = AvaloniaProperty.Register<FieldWrapPanel, double>(nameof(ItemSpacing));
        public static readonly StyledProperty<double> LineSpacingProperty = AvaloniaProperty.Register<FieldWrapPanel, double>(nameof(LineSpacing));

        public double ItemSpacing
        {
            get { return GetValue(ItemSpacingProperty); }
            set { SetValue(ItemSpacingProperty, value); }
        }

        public double LineSpacing
        {
            get { return GetValue(LineSpacingProperty); }
            set { SetValue(LineSpacingProperty, value); }
        }

        static FieldWrapPanel()
        {
            AffectsMeasure<FieldWrapPanel>(ItemSpacingProperty, LineSpacingProperty);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            double width = availableSize.Width;
            Size chipSize = new(width, double.PositiveInfinity);

            // The chips first, so we know how much room is left for the text box
            for (int i = 0; i < Children.Count - 1; i++)
            {
                Children[i].Measure(chipSize);
            }

            if (Children.Count > 0)
            {
                Control last = Children[Children.Count - 1];
                Rect lastRect = Layout(width)[Children.Count - 1];
                last.Measure(new Size(lastRect.Width, double.PositiveInfinity));
            }

            List<Rect> rects = Layout(width);
            double height = 0;
            double usedWidth = 0;
            foreach (Rect rect in rects)
            {
                height = Math.Max(height, rect.Bottom);
                usedWidth = Math.Max(usedWidth, rect.Right);
            }

            return new Size(double.IsInfinity(width) ? usedWidth : width, height);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            List<Rect> rects = Layout(finalSize.Width);
            for (int i = 0; i < Children.Count; i++)
            {
                Children[i].Arrange(rects[i]);
            }

            return finalSize;
        }

        // Works out where each child goes. Items on a line are centred on the tallest one.
        private List<Rect> Layout(double width)
        {
            List<Rect> rects = new();
            List<int> line = new();
            double x = 0;
            double y = 0;
            double lineHeight = 0;

            for (int i = 0; i < Children.Count; i++)
            {
                Control child = Children[i];
                bool isLast = i == Children.Count - 1;
                double childWidth = isLast ? Math.Max(child.MinWidth, 0) : child.DesiredSize.Width;

                // Wrap when it doesn't fit, unless it's first on its line anyway
                double spacing = line.Count > 0 ? ItemSpacing : 0;
                if (line.Count > 0 && x + spacing + childWidth > width)
                {
                    CentreLine(rects, line, lineHeight);
                    line.Clear();
                    x = 0;
                    y += lineHeight + LineSpacing;
                    lineHeight = 0;
                    spacing = 0;
                }

                x += spacing;

                // The text box takes the rest of the line
                if (isLast && double.IsInfinity(width) == false)
                {
                    childWidth = Math.Max(width - x, childWidth);
                }
                else if (isLast)
                {
                    childWidth = Math.Max(child.DesiredSize.Width, childWidth);
                }

                rects.Add(new Rect(x, y, childWidth, child.DesiredSize.Height));
                line.Add(i);
                x += childWidth;
                lineHeight = Math.Max(lineHeight, child.DesiredSize.Height);
            }

            CentreLine(rects, line, lineHeight);
            return rects;
        }

        private static void CentreLine(List<Rect> rects, List<int> line, double lineHeight)
        {
            foreach (int index in line)
            {
                Rect rect = rects[index];
                rects[index] = rect.WithY(rect.Y + (lineHeight - rect.Height) / 2);
            }
        }
    }
}
