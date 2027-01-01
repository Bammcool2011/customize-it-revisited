using System;

namespace CustomizeItRevisited.Core
{
    public struct WindowBounds
    {
        public WindowBounds(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public float X;
        public float Y;
        public float Width;
        public float Height;

        public bool IsInside(float screenWidth, float screenHeight)
        {
            return X >= 0f && Y >= 0f && X + Width <= screenWidth + 0.01f && Y + Height <= screenHeight + 0.01f;
        }
    }

    public sealed class WindowLayoutResult
    {
        internal WindowLayoutResult(WindowBounds editor, WindowBounds manage)
        {
            Editor = editor;
            Manage = manage;
        }

        public WindowBounds Editor { get; private set; }
        public WindowBounds Manage { get; private set; }
    }

    public static class WindowLayout
    {
        public static WindowLayoutResult Compute(float screenWidth, float screenHeight)
        {
            if (screenWidth < 100f)
                screenWidth = 100f;
            if (screenHeight < 100f)
                screenHeight = 100f;

            if (screenWidth >= 1390f)
            {
                float top = Math.Min(56f, screenHeight - 80f);
                float height = Math.Min(690f, Math.Max(120f, screenHeight - 130f));
                float editorWidth = Math.Min(470f, screenWidth - 24f);
                float manageWidth = Math.Min(540f, screenWidth - 24f);
                float editorX = Math.Min(352f, screenWidth - editorWidth - 12f);
                float manageX = Math.Min(844f, screenWidth - manageWidth - 12f);
                return new WindowLayoutResult(
                    new WindowBounds(editorX, top, editorWidth, height),
                    new WindowBounds(manageX, top, manageWidth, height));
            }

            if (screenWidth >= 820f)
            {
                float top = Math.Min(56f, screenHeight - 80f);
                float height = Math.Min(690f, Math.Max(120f, screenHeight - 130f));
                float gap = 12f;
                float editorWidth = (float)Math.Floor((screenWidth - gap * 3f) * 0.46f);
                float manageWidth = screenWidth - gap * 3f - editorWidth;
                return new WindowLayoutResult(
                    new WindowBounds(gap, top, editorWidth, height),
                    new WindowBounds(gap * 2f + editorWidth, top, manageWidth, height));
            }

            float margin = 8f;
            float width = screenWidth - margin * 2f;
            float gapSmall = 6f;
            float editorHeight = (float)Math.Floor((screenHeight - margin * 2f - gapSmall) * 0.51f);
            float manageHeight = screenHeight - margin * 2f - gapSmall - editorHeight;
            return new WindowLayoutResult(
                new WindowBounds(margin, margin, width, editorHeight),
                new WindowBounds(margin, margin + editorHeight + gapSmall, width, manageHeight));
        }
    }
}
