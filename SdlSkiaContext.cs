// // SdlSkiaContext.cs
// // Requires: SkiaSharp NuGet + SDL3 C# bindings (SDL3-CS / SDL3-cs style)
// using System;
// using SDL3            // common SDL3 C# binding namespace; adapt if your binding uses a different namespace
// using SkiaSharp;

// public sealed class SdlSkiaContext : IDisposable
// {
//     public IntPtr Window { get; private set; }
//     public IntPtr Renderer { get; private set; }

//     private SKSurface _surface;
//     private SKImageInfo _info;
//     private IntPtr _texture = IntPtr.Zero;

//     public SKCanvas Canvas => _surface.Canvas;
//     public int Width => _info.Width;
//     public int Height => _info.Height;

//     /// <summary>
//     /// Create an SDL3 window + renderer and a Skia software surface sized to the window.
//     /// </summary>
//     public SdlSkiaContext(int width, int height, string title)
//     {
//         // Initialize SDL with video subsystem
//         if (!SDL.Init(SDLInitFlags.Video))
//             throw new Exception("SDL.Init(SDLInitFlags.Video) failed: " + SDL.GetError());

//         // Create window (title, width, height, flags)
//         Window = SDL.CreateWindow(title, SDL.WindowPosUndefined, SDL.WindowPosUndefined, width, height, SDLWindowFlags.Resizable);
//         if (Window == IntPtr.Zero)
//             throw new Exception("SDL.CreateWindow failed: " + SDL.GetError());

//         // Create a renderer for the window (null driver selects default backend)
//         Renderer = SDL.CreateRenderer(Window, null);
//         if (Renderer == IntPtr.Zero)
//             throw new Exception("SDL.CreateRenderer failed: " + SDL.GetError());

//         // Create Skia software surface sized to the created window
//         CreateSurface();
//     }

//     private void CreateSurface()
//     {
//         // Query current window size (important for window managers that adjust requested size)
//         SDL.GetWindowSize(Window, out int w, out int h);

//         // Guard against zero dimension (can happen on some platforms briefly)
//         if (w <= 0) w = Math.Max(1, _info.Width);
//         if (h <= 0) h = Math.Max(1, _info.Height);

//         _info = new SKImageInfo(w, h, SKColorType.Bgra8888, SKAlphaType.Premul);

//         // Dispose old surface if present
//         _surface?.Dispose();

//         // Create a software Skia surface (CPU-backed)
//         // Note: SKSurface.Create(info) gives us a surface that owns its pixels.
//         _surface = SKSurface.Create(_info);

//         // If there was a texture allocated for the previous size, destroy it so it'll be recreated on next Present()
//         if (_texture != IntPtr.Zero)
//         {
//             SDL.DestroyTexture(_texture);
//             _texture = IntPtr.Zero;
//         }
//     }

//     /// <summary>
//     /// Call this for SDL events that might affect the rendering surface (e.g., resize).
//     /// Pass the SDL.Event you received from SDL.PollEvent.
//     /// </summary>
//     public void HandleEvent(SDL.Event ev)
//     {
//         // SDL3 event model: check for Window events and specifically Resized
//         if (ev.Type == SDL.EventType.Window)
//         {
//             var wev = ev.Window;
//             if (wev.Type == SDLWindowEventID.Resized)
//             {
//                 // wev.Data1 / Data2 are new width/height in many SDL3 C# bindings
//                 int newW = wev.Data1;
//                 int newH = wev.Data2;

//                 // Defensive: ensure non-zero
//                 if (newW <= 0 || newH <= 0)
//                 {
//                     // Fallback to querying window size
//                     SDL.GetWindowSize(Window, out newW, out newH);
//                 }

//                 // Recreate Skia surface with new size
//                 _info = new SKImageInfo(newW, newH, SKColorType.Bgra8888, SKAlphaType.Premul);
//                 _surface?.Dispose();
//                 _surface = SKSurface.Create(_info);

//                 // Destroy old texture so it'll be recreated at new size
//                 if (_texture != IntPtr.Zero)
//                 {
//                     SDL.DestroyTexture(_texture);
//                     _texture = IntPtr.Zero;
//                 }
//             }
//         }
//     }

//     /// <summary>
//     /// Upload Skia surface pixels to an SDL texture, then render the texture to the window.
//     /// Call once per frame after drawing.
//     /// </summary>
//     public void Present()
//     {
//         if (_surface == null)
//             return;

//         using var snapshot = _surface.Snapshot();
//         using var pixmap = snapshot.PeekPixels();

//         if (pixmap == null || pixmap.GetPixels() == IntPtr.Zero)
//             return;

//         // Create the streaming texture if not present
//         if (_texture == IntPtr.Zero)
//         {
//             // Use BGRA8888 (Skia's BGRA) and streaming access so we can update pixels each frame
//             _texture = SDL.CreateTexture(Renderer, SDLPixelFormat.BGRA8888, SDLTextureAccess.Streaming, Width, Height);
//             if (_texture == IntPtr.Zero)
//                 throw new Exception("SDL.CreateTexture failed: " + SDL.GetError());
//         }

//         // Update SDL texture with Skia pixel buffer
//         // Note: pixmap.RowBytes is the pitch we must pass
//         SDL.UpdateTexture(_texture, IntPtr.Zero, pixmap.GetPixels(), pixmap.RowBytes);

//         // Render texture to the current render target (the window)
//         SDL.RenderClear(Renderer);
//         SDL.RenderTexture(Renderer, _texture, IntPtr.Zero, IntPtr.Zero);
//         SDL.RenderPresent(Renderer);
//     }

//     public void Dispose()
//     {
//         // Dispose Skia surface
//         _surface?.Dispose();
//         _surface = null;

//         // Destroy texture
//         if (_texture != IntPtr.Zero)
//         {
//             SDL.DestroyTexture(_texture);
//             _texture = IntPtr.Zero;
//         }

//         // Destroy renderer & window
//         if (Renderer != IntPtr.Zero)
//         {
//             SDL.DestroyRenderer(Renderer);
//             Renderer = IntPtr.Zero;
//         }

//         if (Window != IntPtr.Zero)
//         {
//             SDL.DestroyWindow(Window);
//             Window = IntPtr.Zero;
//         }

//         // Quit SDL
//         SDL.Quit();
//     }
// }
