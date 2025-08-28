using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace AEB.PlayFab.Base
{
    public static class Loader
    {
        public static async Task<Sprite> LoadSprite(string url)
        {
            var sprites = await LoadSprites(new List<string> { url });
            return sprites.Count > 0 ? sprites[0] : null;
        }

        public static async Task<List<Sprite>> LoadSprites(List<string> urls, Action<List<Sprite>> onComplete = null)
        {
            List<Sprite> sprites = new List<Sprite>(new Sprite[urls.Count]);

            var tcs = new TaskCompletionSource<List<Sprite>>();

            LoadSpriteAtIndex(0, urls, sprites, loadedSprites =>
            {
                onComplete?.Invoke(loadedSprites);
                tcs.SetResult(loadedSprites);
            });

            return await tcs.Task;
        }

        static void LoadSpriteAtIndex(int index, List<string> urls, List<Sprite> sprites, Action<List<Sprite>> onComplete)
        {
            if (index >= urls.Count)
            {
                onComplete?.Invoke(sprites);
                return;
            }

            string url = urls[index];
            if (string.IsNullOrEmpty(url))
            {
                sprites[index] = null;
                LoadSpriteAtIndex(index + 1, urls, sprites, onComplete);
                return;
            }

            UnityWebRequest uwr = UnityWebRequestTexture.GetTexture(url);
            uwr.SendWebRequest().completed += operation =>
            {
#if UNITY_2020_1_OR_NEWER
                if (uwr.result != UnityWebRequest.Result.Success)
#else
            if (uwr.isNetworkError || uwr.isHttpError)
#endif
                {
                    Debug.LogError($"Error downloading image: {uwr.error}");
                    sprites[index] = null;
                }
                else
                {
                    Texture2D texture = DownloadHandlerTexture.GetContent(uwr);
                    if (texture != null)
                    {
                        sprites[index] = Sprite.Create(texture,
                            new Rect(0, 0, texture.width, texture.height),
                            new Vector2(0.5f, 0.5f));
                    }
                    else
                    {
                        Debug.LogError("Failed to load texture from downloaded data.");
                        sprites[index] = null;
                    }
                }

                uwr.Dispose();

                LoadSpriteAtIndex(index + 1, urls, sprites, onComplete);
            };
        }
    }
}
