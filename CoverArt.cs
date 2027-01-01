using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using Windows.Storage.Streams;

partial class Island {
    bool artworkDirty=true;
    string artworkStatus="No thumbnail";
    async Task<BitmapImage> ReadCover(IRandomAccessStreamReference reference){
        if(reference==null){artworkStatus="No thumbnail";return null;}
        try{
            using(var input=await Result(reference.OpenReadAsync()))
            using(var source=new DataReader(input.GetInputStreamAt(0)))
            using(var image=new MemoryStream()){
                source.InputStreamOptions=InputStreamOptions.Partial;
                while(true){
                    var request=source.LoadAsync(32768);
                    var count=await Result<uint>(request);
                    if(count==0)break;
                    var chunk=new byte[count];source.ReadBytes(chunk);
                    if(image.Length+count>8000000)throw new InvalidDataException();
                    image.Write(chunk,0,chunk.Length);
                }
                if(image.Length==0){artworkStatus="Empty stream";return null;}
                var bytes=image.ToArray();
                var bmp=await Task.Run(()=>Picture(bytes,200));
                artworkStatus="Decoded "+bmp.PixelWidth+"x"+bmp.PixelHeight;
                return bmp;
            }
        }catch(Exception ex){artworkStatus=ex.GetType().Name+" "+ex.HResult.ToString("X");return null;}
    }
    int coverAttempt;
    async void RetryCover(int generation){
        if(coverAttempt>=3)return;
        int delay=new[]{260,780,1800}[coverAttempt++];
        await Task.Delay(delay);
        if(!IsLoaded||generation!=mediaGeneration||cover!=null||session==null)return;
        metadataDirty=true;if(!reading&&!animating)MediaTick();
    }
}
