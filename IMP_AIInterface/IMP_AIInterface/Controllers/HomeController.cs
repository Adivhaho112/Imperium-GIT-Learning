using OpenAI.Chat;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Net.Http;
using System.Net;
using System.Net.Http.Headers;
using Newtonsoft.Json;
using System.Text;
using static System.Net.WebRequestMethods;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using System.Configuration;
using SYSPROWCFServicesClientLibraryCOM;
using System.ServiceModel;
using System.ServiceModel.Channels;
using System.Xml;


namespace IMP_AIInterface.Controllers
{
    public class HomeController : Controller
    {
        private readonly string _apiKey = "";
        private readonly string SYSPRO_API_KEY = "";
        private readonly string sysproUrl = "";
        private readonly string API_Url = "";
        private readonly string tcpPort = "";
        private string strSYSPROInterfaceCompanyPassword;
        private string strSYSPROInterfaceOperator;
        private string strSYSPROInterfaceOperatorPassword;
        private string str_SYSPRO_SESSION = string.Empty;
        private string Result;
        private string strCompany;
        private string strResults;
        private string Str_Xmlin;

        private SYSPROWCFServicesPrimitiveClient pSYSPROClient;

        public HomeController()
        {
            this.sysproUrl = ConfigurationManager.AppSettings["sysproUrl"];
            this._apiKey = ConfigurationManager.AppSettings["AIInterface_Key"];
            this.API_Url = ConfigurationManager.AppSettings["API_Url"];
            this.tcpPort = ConfigurationManager.AppSettings["tcpPort"];
            this.strCompany = ConfigurationManager.AppSettings["strSYSPROInterfaceCompany"];
            this.strSYSPROInterfaceOperatorPassword = ConfigurationManager.AppSettings["strSYSPROInterfaceOperatorPassword"];
            this.strSYSPROInterfaceOperator = ConfigurationManager.AppSettings["strSYSPROInterfaceOperator"];
            this.Str_Xmlin = "";//ConfigurationManager.AppSettings["Str_Xmlin"];

            //NetTcpBinding binding = new NetTcpBinding(SecurityMode.None)
            //{
            //    MaxReceivedMessageSize = int.MaxValue,
            //    SendTimeout = TimeSpan.FromMinutes(10),
            //    ReceiveTimeout = TimeSpan.FromMinutes(10)
            //};

            string ip = ConfigurationManager.AppSettings["SysproIp"];
            string port = ConfigurationManager.AppSettings["tcpPort"];

            // Build correct Net.TCP URL
            string endpointUrl = $"net.tcp://{ip}:{port}/SYSPROWCFService";

            // Initialize client
            pSYSPROClient = new SYSPROWCFServicesPrimitiveClient(endpointUrl, SYSPROWCFBinding.NetTcp);


        }

        public ActionResult Index()
        {
            return View();
        }

        //[HttpPost]
        //public async Task<ActionResult> CallSysproAI(string prompt)
        //{
        //    if (string.IsNullOrWhiteSpace(prompt))
        //        return Json(new { response = "Please provide an item code." });

        //    // SYSPRO API URL with company code

        //    // Use secure storage for your API key, e.g., environment variable
        //    string sysproApiKey = Environment.GetEnvironmentVariable(SYSPRO_API_KEY);

        //    try
        //    {
        //        using (HttpClient client = new HttpClient())
        //        {
        //            client.DefaultRequestHeaders.Authorization =
        //                new AuthenticationHeaderValue("Bearer", "abc123def456gh789ijkl012mnop345qrst678");

        //            // Create JSON payload
        //            var payload = new { ItemCode = prompt };
        //            var content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");

        //            // Call SYSPRO API
        //            HttpResponseMessage response = await client.PostAsync(sysproUrl, content);

        //            if (response.IsSuccessStatusCode)
        //            {
        //                string result = await response.Content.ReadAsStringAsync();
        //                return Json(new { response = result });
        //            }
        //            else
        //            {
        //                return Json(new { response = $"SYSPRO API error: {response.StatusCode}" });
        //            }
        //        }
        //    }
        //    catch (HttpRequestException httpEx)
        //    {
        //        return Json(new { response = "HTTP request failed: " + httpEx.Message });
        //    }
        //    catch (Exception ex)
        //    {
        //        return Json(new { response = "Error: " + ex.Message });
        //    }
        //}

        private string ITFSysproLogin()
        {
            try
            {
                string syspro_session;

                syspro_session = this.pSYSPROClient.Logon(strSYSPROInterfaceOperator.Trim(),
                                                         strSYSPROInterfaceOperatorPassword.Trim(),
                                                         this.strCompany.Trim(), "");


                return syspro_session;
            }
            catch (Exception pExcept)
            {
                //MessageBox.Show("Error in ITFSysproLogin: " + pExcept.Message);
                throw pExcept;
            }
        }

        [HttpPost]

        public async Task<ActionResult> CallSysproAIInvQuery(string prompt)
        {
            try
            {
                this.str_SYSPRO_SESSION = ITFSysproLogin();

                // -----------------------------
                // STEP 1: Get all stock codes
                // -----------------------------
                string browseXml = @"
                      <Browse>
                          <BrowseName>InvMaster</BrowseName>
                          <Columns>
                              <Column>
                                  <ColumnName>StockCode</ColumnName>
                              </Column>
                          </Columns>
                      </Browse>";



                string browseResponse = this.pSYSPROClient.QueryBrowse(
                    this.str_SYSPRO_SESSION,
                    browseXml
                );

                XmlDocument browseDoc = new XmlDocument();
                browseDoc.LoadXml(browseResponse);

                XmlNodeList stockNodes = browseDoc.SelectNodes("//StockCode");

                if (stockNodes == null || stockNodes.Count == 0)
                {
                    return Json(new { response = "No stock codes found." });
                }

                // -----------------------------
                // STEP 2: Loop INVQRY
                // -----------------------------
                StringBuilder html = new StringBuilder();

                html.Append(@"
        <table border='0.5' style='border-collapse:collapse;width:100%'>
            <thead>
                <tr>
                    <th>Stock Code</th>
                    <th>Description</th>
                    <th>allocated</th>
                    <th>backOrder</th>
                    <th>Outstanding Qty</th>
                </tr>
            </thead>
            <tbody>");

                foreach (XmlNode stock in stockNodes)
                {
                    string stockCode = stock["Value"]?.InnerText;
                    if (string.IsNullOrWhiteSpace(stockCode))
                        continue;

                    string parametersXml = $@"
            <Query xmlns:xsd=""http://www.w3.org/2000/10/XMLSchema-instance""
                   xsd:noNamespaceSchemaLocation=""INVQRY.XSD"">
                <key>
                    <stockcode>{System.Security.SecurityElement.Escape(stockCode)}</stockcode>
                </key>
            </Query>";

                    string invResponse = this.pSYSPROClient.QueryQuery(
                        this.str_SYSPRO_SESSION,
                        "INVQRY",
                        parametersXml
                    );

                    XmlDocument invDoc = new XmlDocument();
                    invDoc.LoadXml(invResponse);

                    XmlNode item = invDoc.SelectSingleNode("//StockItem");
                    if (item == null)
                        continue;

                    decimal allocated = decimal.Parse(item["QtyAllocated"]?.InnerText ?? "0");
                    decimal backOrder = decimal.Parse(item["QtyBackOrder"]?.InnerText ?? "0");

                    html.Append($@"
                <tr>
                    <td>{stockCode}</td>
                    <td>{item["Description"]?.InnerText}</td>
                    <td style='text-align:center'>{allocated}</td>
                    <td style='text-align:center'>{backOrder}</td>
                    <td style='text-align:center;font-weight:bold'>{allocated + backOrder}</td>
                </tr>");
                }

                html.Append("</tbody></table>");

                return Json(new { response = html.ToString() });
            }
            catch (Exception ex)
            {
                return Json(new { response = "SYSPRO error: " + ex.Message });
            }
        }

        public async Task<ActionResult> CallSysproAIPORQuery(string prompt)
        {
            try
            {
                this.str_SYSPRO_SESSION = ITFSysproLogin();

                // -----------------------------
                // STEP 1: Browse all Purchase Orders
                // -----------------------------
                string browseXml = @"
                       <Browse>
                           <BrowseName>PorMasterHdr</BrowseName>
                           <Columns>
                               <Column>
                                   <ColumnName>PurchaseOrder</ColumnName>
                               </Column>
                           </Columns>
                       </Browse>";

                string browseResponse = this.pSYSPROClient.QueryBrowse(
                    this.str_SYSPRO_SESSION,
                    browseXml
                );

                XmlDocument browseDoc = new XmlDocument();
                browseDoc.LoadXml(browseResponse);

                XmlNodeList poNodes = browseDoc.SelectNodes("//PurchaseOrder");

                if (poNodes == null || poNodes.Count == 0)
                {
                    return Json(new { response = "No purchase orders found." });
                }

                // -----------------------------
                // STEP 2: Loop through Purchase Orders
                // -----------------------------
                StringBuilder html = new StringBuilder();

                /* Export button */
                html.Append(@"<button onclick='exportToExcel()'>Export to Excel</button><br/><br/>");

                /* Table start */
                html.Append(@"
                <table id='poTable' border='0.5' style='border-collapse:collapse;width:100%'>
                    <thead>
                        <tr>
                            <th>Purchase Order</th>
                            <th>Line</th>
                            <th>Stock Code</th>
                            <th>Description</th>
                            <th>Price</th>
                            <th>Qty Ordered</th>
                            <th>Qty Received</th>
                            <th>Qty Outstanding</th>
                        </tr>
                    </thead>
                    <tbody>
                ");
                
                /* Data */
                foreach (XmlNode poNode in poNodes)
                {
                    string poNumber = poNode["Value"]?.InnerText;
                    if (string.IsNullOrWhiteSpace(poNumber))
                        continue;

                    string parametersXml = $@"
                    <Query xmlns:xsd=""http://www.w3.org/2000/10/XMLSchema-instance"" 
                           xsd:noNamespaceSchemaLocation=""PORQRY.XSD"">
                        <Key>
                            <PurchaseOrder>{System.Security.SecurityElement.Escape(poNumber)}</PurchaseOrder>
                        </Key>
                    </Query>";

                    string porResponse = this.pSYSPROClient.QueryQuery(
                        this.str_SYSPRO_SESSION,
                        "PORQRY",
                        parametersXml
                    );

                    XmlDocument porDoc = new XmlDocument();
                    porDoc.LoadXml(porResponse);

                    XmlNodeList lineItems = porDoc.SelectNodes("//Merchandise");
                    if (lineItems == null) continue;

                    foreach (XmlNode line in lineItems)
                    {
                        decimal Line = decimal.Parse(line["Line"]?.InnerText ?? "0");
                        string stockCode = line["MStockCode"]?.InnerText ?? "";
                        string description = line["MStockDes"]?.InnerText ?? "";
                        decimal qtyOrdered = decimal.Parse(line["MOrderQty"]?.InnerText ?? "0");
                        decimal MPrice = decimal.Parse(line["MPrice"]?.InnerText ?? "0");
                        decimal MReceivedQty = decimal.Parse(line["MReceivedQty"]?.InnerText ?? "0");
                        decimal qtyOutstanding = decimal.Parse(line["MOutstandingQty"]?.InnerText ?? "0");

                        html.Append($@"
                        <tr>
                            <td>{poNumber}</td>
                            <td>{Line}</td>
                            <td>{stockCode}</td>
                            <td>{description}</td>
                            <td style='text-align:center'>{MPrice:0.00}</td>
                            <td style='text-align:center'>{qtyOrdered:0.##}</td>
                            <td style='text-align:center'>{MReceivedQty:0.##}</td>
                            <td style='text-align:center;font-weight:bold'>{qtyOutstanding:0.##}</td>
                        </tr>");
                    }
                }

                /* Table end */
                html.Append(@"
                </tbody>
                            </table>
                            ");
                            
                                            /* Export script */
                                            html.Append(@"
                            <script>
                            function exportToExcel() {
                                var table = document.getElementById('poTable').outerHTML;
                                var dataType = 'application/vnd.ms-excel';
                                var fileName = 'PurchaseOrders.xls';
                            
                                var link = document.createElement('a');
                                document.body.appendChild(link);
                            
                                link.href = 'data:' + dataType + ', ' + encodeURIComponent(table);
                                link.download = fileName;
                                link.click();
                            }
                </script>
                ");
                

                return Json(new { response = html.ToString() });
            }
            catch (Exception ex)
            {
                return Json(new { response = "SYSPRO error: " + ex.Message });
            }
        }

        [HttpPost]
        public async Task<ActionResult> RTO_Information(string prompt)
        {
            try
            {
                prompt = prompt.ToLower();

                if (prompt.Contains("today's purchase order report"))
                {
                    return await GetPurchaseOrderReport(prompt);
                }
                else if (prompt.Contains("today purchase order report"))
                {
                    return await GetPurchaseOrderReport(prompt);
                }
                else if (prompt.Contains("purchase order report"))
                {
                    return await GetPurchaseOrderReport(prompt);
                }
                else if (prompt.Contains("purchase order summary"))
                {
                    return await GetPurchaseOrderReport(prompt);
                }
                else if (prompt.Contains("purchase order summary"))
                {
                    return await GetPurchaseOrderReport(prompt);
                }
                else if (prompt.Contains("report per buyer"))
                {
                    // Remove the trigger phrase
                    string afterPhrase = prompt.Substring(prompt.IndexOf("report per buyer") + "report per buyer".Length)
                                               .Trim();

                    // Split by space and remove empty entries
                    string buyerCode = afterPhrase.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault().ToUpper();

                    if (string.IsNullOrEmpty(buyerCode))
                        return Json(new { response = "⚠️ Please specify a buyer code after 'report per buyer'." });

                    return await GetPurchaseOrderBuyerReport(prompt, buyerCode);
                }
                else if (prompt.Contains("buyer"))
                {
                    // Optionally, handle generic buyer requests differently
                    return await GetPurchaseOrderBuyerReport(prompt, null);
                }
                else if (prompt.Contains("stock allocation & backorder summary"))
                {

                    return await CallSysproAIInvQuery(prompt);
                }
                else if (prompt.Contains("outstanding purchase orders"))
                {

                    return await CallSysproAIPORQuery(prompt);
                }
                else
                {
                    string aiAnswer = await AskGemini(prompt);
                    //AskAI(string prompt)

                    return Json(new { response = aiAnswer });
                }

            }
            catch (Exception ex)
            {
                return Json(new { response = "Error: " + ex.Message });
            }
        }

        public async Task<string> AskGemini(string prompt)
        {
            string model = "gemini-2.0-flash";
            string url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={this._apiKey}";

            var requestData = new
            {
                contents = new[]
                {
            new
            {
                parts = new[]
                {
                    new { text = prompt }
                }
            }
            },
                generationConfig = new
                {
                    temperature = 0.7,
                    maxOutputTokens = 512
                }
            };

            using (var client = new HttpClient())
            {
                var json = JsonConvert.SerializeObject(requestData);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var response = await client.PostAsync(url, content);

                var resultJson = await response.Content.ReadAsStringAsync();
                dynamic obj = JsonConvert.DeserializeObject(resultJson);

                if (!response.IsSuccessStatusCode)
                {
                    // Extract AI text safely
                    string answer = obj?.candidates?[0]?.content?.parts?[0]?.text ?? "No additional details provided.";
                    // Highlight and auto-link URLs
                  

                    // Highlight keywords
                    var importantWords = new[] { "error", "warning", "success", "important", "failed", "fail" };
                    foreach (var word in importantWords)
                    {
                        answer = Regex.Replace(
                            answer,
                            word,
                            m => $"<mark>{m.Value}</mark>",
                            RegexOptions.IgnoreCase
                        );
                    }

                    // Convert Markdown bold (**...**) to <b>...</b>
                    answer = Regex.Replace(answer, @"\*\*(.+?)\*\*", "<b>$1</b>");

                    // Convert newlines to <br>
                    answer = answer.Replace("\n", "<br>");

                    answer = Regex.Replace(
                      answer,
                      @"(https?:\/\/[^\s]+|www\.[^\s]+)",
                      match => $"<mark><a href='{match.Value}' target='_blank'>{match.Value}</a></mark>",
                      RegexOptions.IgnoreCase
                    );

                    // Build a nice error block
                    string apiError = await response.Content.ReadAsStringAsync();

                    string htmlMessage = $@"
                        <div style='border:1px solid #f00;padding:10px;border-radius:6px;background:#ffeaea;'>
                            <h3 style='color:#b30000;margin-top:0;'>⚠ Gemini API Error</h3>
                            <p><b>Status:</b> {response.StatusCode}</p>
                            <p><b>Details:</b> {apiError}</p>
                            <hr>
                            <h4>🔍 AI Explanation:</h4>
                            <p>{answer}</p>
                        </div>
                    ";

                    return htmlMessage;
                }

                try
                {
                    string answer =
                        obj?.candidates?[0]?.content?.parts?[0]?.text;

                    if (string.IsNullOrWhiteSpace(answer))
                        return "⚠ Gemini returned an empty response";

                    // highlight keywords
                    var importantWords = new[] { "error", "warning", "success", "important", "failed", "fail" };
                    foreach (var word in importantWords)
                    {
                        answer = Regex.Replace(answer,
                            word,
                            $"<mark>{word}</mark>",
                            RegexOptions.IgnoreCase);
                    }

                    // Markdown bold formatting
                    answer = Regex.Replace(answer, @"\*\*(.+?)\*\*", "<b>$1</b>");

                    // Newlines
                    answer = answer.Replace("\n", "<br>");

                    answer = Regex.Replace(
                    answer,
                    @"(https?:\/\/[^\s]+|www\.[^\s]+)",
                    match => $"<mark><a href='{match.Value}' target='_blank'>{match.Value}</a></mark>",
                    RegexOptions.IgnoreCase
                    );

                    return answer;
                }
                catch (Exception ex)
                {
                    return $"⚠ Error parsing Gemini response: {ex.Message}";
                }
            }
        }

        private async Task<JsonResult> GetPurchaseOrderReport(string prompt)
        {
            string Url = API_Url + "PorHeader_Infor";
            using (var httpClient = new HttpClient())
            {
                var response = await httpClient.GetAsync(Url);
                if (!response.IsSuccessStatusCode)
                    return Json(new { response = "❌ Failed to fetch data from API." });

                var jsonData = await response.Content.ReadAsStringAsync();
                var jsonObj = Newtonsoft.Json.Linq.JObject.Parse(jsonData);
                var porData = jsonObj["result"]?.ToObject<List<dynamic>>();

                if (porData == null || !porData.Any())
                    return Json(new { response = "⚠️ No data found." });

                var today = DateTime.Today;
                var filtered = porData.Where(d => DateTime.Parse(d.i_PORDate.ToString()).Date == today).ToList();

                // Generate HTML table
                var columnMapping = new Dictionary<string, string>
        {
            { "i_POR_No", "POR No" },
            { "i_SYSPRO_PONumber", "SYSPRO PO Number" },
            { "i_PORDate", "Date" },
            { "i_BuyerName", "Buyer Name" },
            { "poR_AuthLevelAmount", "Purchase Order Amount" }
        };

                string tableHtml = GenerateHtmlTable(filtered, columnMapping );
                return Json(new { response = tableHtml });
            }
        }

        private async Task<JsonResult> GetPurchaseOrderBuyerReport(string prompt, string buyerCode = null)
        {
            string Url = API_Url + "PorHeader_Infor";
            using (var httpClient = new HttpClient())
            {
                var response = await httpClient.GetAsync(Url);
                if (!response.IsSuccessStatusCode)
                    return Json(new { response = "❌ Failed to fetch data from API." });

                var jsonData = await response.Content.ReadAsStringAsync();
                var jsonObj = Newtonsoft.Json.Linq.JObject.Parse(jsonData);
                var porData = jsonObj["result"]?.ToObject<List<dynamic>>();

                if (porData == null || !porData.Any())
                    return Json(new { response = "⚠️ No data found." });

                //buyerCode = prompt;
                // Optional: filter by buyerCode if provided
                var filtered = porData;
                if (!string.IsNullOrEmpty(buyerCode))
                {
                    filtered = porData
                        .Where(d => d.i_BuyerCode != null && d.i_BuyerCode.ToString().Equals(buyerCode, StringComparison.OrdinalIgnoreCase))
                        .ToList();
                }
                //i_BuyerCode

                // Generate HTML table
                var columnMapping = new Dictionary<string, string>
                {
                    { "i_POR_No", "POR No" },
                    { "i_SYSPRO_PONumber", "SYSPRO PO Number" },
                    { "i_PORDate", "Date" },
                    { "i_BuyerName", "Buyer Name" },
                    { "poR_AuthLevelAmount", "Purchase Order Amount" }
                };

                string tableHtml = GenerateHtmlTable(filtered, columnMapping);

                return Json(new { response = tableHtml });
            }
        }

        private string GenerateHtmlTable(IEnumerable<dynamic> data, Dictionary<string, string> columns)
        {
            string tableHtml = "<table class='table table-striped table-bordered'><thead><tr>";

            // Headers
            foreach (var col in columns)
                tableHtml += $"<th>{col.Value}</th>";

            tableHtml += "</tr></thead><tbody>";

            decimal totalAmount = 0;

            // Buyer summary dictionary
            Dictionary<string, decimal> buyerSummary = new Dictionary<string, decimal>();

            foreach (var row in data)
            {
                tableHtml += "<tr>";

                foreach (var col in columns)
                {
                    var value = row[col.Key];

                    // Track total amount
                    if (col.Key == "poR_AuthLevelAmount" && value != null)
                    {
                        decimal amount = Convert.ToDecimal(value);
                        totalAmount += amount;

                        // Track per buyer
                        string buyer = row["i_BuyerName"] ?? "Unknown Buyer";
                        if (!buyerSummary.ContainsKey(buyer))
                            buyerSummary[buyer] = 0;

                        buyerSummary[buyer] += amount;
                    }

                    tableHtml += $"<td>{value}</td>";
                }

                tableHtml += "</tr>";
            }

            // Add total row
            tableHtml += "<tr>";
            foreach (var col in columns)
            {
                if (col.Key == "poR_AuthLevelAmount")
                    tableHtml += $"<td><strong>{totalAmount:C}</strong></td>";
                else if (col.Key == "i_POR_No")
                    tableHtml += "<td><strong>Total:</strong></td>";
                else
                    tableHtml += "<td></td>";
            }
            tableHtml += "</tr></tbody></table>";

            // Summary paragraph
            string summaryHtml = $"<p style='margin-top:15px;'>Total orders: {data.Count()}, total amount: {totalAmount:C}</p>";

            // Buyer summary table
            string buyerSummaryHtml = "<h4>Summary Per Buyer</h4>";
            buyerSummaryHtml += "<table class='table table-bordered'><thead><tr><th>Buyer</th><th>Total Amount</th></tr></thead><tbody>";

            foreach (var item in buyerSummary)
            {
                buyerSummaryHtml += $"<tr><td>{item.Key}</td><td>{item.Value:C}</td></tr>";
            }

            buyerSummaryHtml += "</tbody></table>";

            // Explanation
            string explanationHtml =
                "<p style='margin-top:15px; font-size:14px;'>" +
                "The above table provides a detailed breakdown of Purchase Orders including POR Number, " +
                "SYSPRO PO Number, Date, Buyer Name, and the Purchase Order Amount. A total row is included " +
                "at the bottom summarizing the full monetary value of all listed orders. " +
                "Additionally, a 'Summary Per Buyer' section shows how much each buyer is responsible for, " +
                "allowing for quick analysis of procurement activity by individual buyers. would like to generate Purchase Order" +
                "</p>";

            return tableHtml + summaryHtml + buyerSummaryHtml + explanationHtml;
        }

    }
}