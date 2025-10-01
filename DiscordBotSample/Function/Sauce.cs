#pragma warning disable CS0246 // El nombre del tipo o del espacio de nombres 'SaucenaoApi' no se encontró (¿falta una directiva using o una referencia de ensamblado?)
#pragma warning restore CS0246 // El nombre del tipo o del espacio de nombres 'SaucenaoApi' no se encontró (¿falta una directiva using o una referencia de ensamblado?)
using System.Collections.Generic;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace DiscordBotSample.Function
{
    internal class Sauce
    {
        public static async Task SauceNao(string url, string ApiKey)
        {
            //var json = new WebClient().DownloadString($"https://saucenao.com/search.php?db=999&output_type=2&api_key={ApiKey}&testmode=1&numres=16&url={url}");
            //SaucenaoResponse SauceData = JsonSerializer.Deserialize<SaucenaoResponse>(json);
        }

//        public partial class SaucenaoResponse
//        {
//            [JsonPropertyName("header")]
//#pragma warning disable CS0246 // El nombre del tipo o del espacio de nombres 'Result' no se encontró (¿falta una directiva using o una referencia de ensamblado?)
//            public List<Result> Header { get; set; }
//#pragma warning restore CS0246 // El nombre del tipo o del espacio de nombres 'Result' no se encontró (¿falta una directiva using o una referencia de ensamblado?)

//            [JsonPropertyName("results")]
//#pragma warning disable CS0246 // El nombre del tipo o del espacio de nombres 'Result' no se encontró (¿falta una directiva using o una referencia de ensamblado?)
//            public List<Result> Results { get; set; }
//#pragma warning restore CS0246 // El nombre del tipo o del espacio de nombres 'Result' no se encontró (¿falta una directiva using o una referencia de ensamblado?)
//        }     
    }
}
