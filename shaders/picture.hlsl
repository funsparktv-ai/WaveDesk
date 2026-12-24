// Your wallpaper, a picture, or a video frame.
float3 scene(float2 px, float stars) { return photo.SampleLevel(soft, px / res * fit.xy + fit.zw, 0).rgb; }
