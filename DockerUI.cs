using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Application = System.Windows.Application;
using Button = System.Windows.Controls.Button;
using Microsoft.Win32;
using VGCore = global::Corel.Interop.VGCore;
using cdrUnit = Corel.Interop.VGCore.cdrUnit;
using cdrReferencePoint = Corel.Interop.VGCore.cdrReferencePoint;
using cdrFilter = Corel.Interop.VGCore.cdrFilter;
using cdrShapeType = Corel.Interop.VGCore.cdrShapeType;
using MessageBox = System.Windows.MessageBox;
using Path = System.IO.Path;
namespace larmPDF {
public sealed class DockerUI : UserControl {
 readonly Corel.Interop.VGCore.Application app;
 readonly TextBox path = new TextBox { IsReadOnly=true }, dpi = new TextBox { Text="300" }, log = new TextBox { IsReadOnly=true, TextWrapping=TextWrapping.Wrap, AcceptsReturn=true, Height=150, VerticalScrollBarVisibility=ScrollBarVisibility.Auto };
 readonly CheckBox autoCmyk = new CheckBox { Content="Auto CMYK", IsChecked=true, ToolTip="Convert newly imported artwork to CMYK in CorelDRAW. PNG/SVG files remain unchanged." };
 readonly CheckBox append = new CheckBox { Content="Append to active document" };
 readonly ProgressBar progress = new ProgressBar { Height=6 };
 readonly StackPanel panel = new StackPanel { Margin=new Thickness(12) };
 string folder;
 public DockerUI(Corel.Interop.VGCore.Application application) {
 app=application; Background=new SolidColorBrush(Color.FromRgb(17,24,39)); panel.Background=Background;
 panel.Resources.Add(typeof(TextBlock), new Style(typeof(TextBlock)) { Setters={new Setter(TextBlock.ForegroundProperty,Brushes.White)} });
 panel.Resources.Add(typeof(CheckBox), new Style(typeof(CheckBox)) { Setters={new Setter(CheckBox.ForegroundProperty,Brushes.White)} });
 Content=new ScrollViewer { Content=panel, VerticalScrollBarVisibility=ScrollBarVisibility.Auto };
 panel.Children.Add(new TextBlock { Text="larmPDF", FontSize=24, FontWeight=FontWeights.Bold });
 panel.Children.Add(new TextBlock { Text="PDF to PNG. Direct to CorelDRAW.", TextWrapping=TextWrapping.Wrap });
 var drop=new Border { AllowDrop=true, Background=new SolidColorBrush(Color.FromRgb(29,44,60)), Padding=new Thickness(16), Child=new TextBlock { Text="DROP PDF HERE", Foreground=Brushes.White, TextAlignment=TextAlignment.Center } }; 
 drop.DragOver+=(sender,e)=>{ e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None; e.Handled=true; };
 drop.Drop+=(sender,e)=>{ var files=e.Data.GetData(DataFormats.FileDrop) as string[]; if(files!=null && files.Length==1 && System.IO.Path.GetExtension(files[0]).Equals(".pdf",StringComparison.OrdinalIgnoreCase))path.Text=files[0]; else Say("Drop one PDF at a time."); e.Handled=true; }; Add(drop);
 Add(path); Button("Browse PDF…", (s,e)=>{var f=new OpenFileDialog { Filter="PDF files|*.pdf" }; if(f.ShowDialog()==true) path.Text=f.FileName;});
 Add(new TextBlock { Text="Rendering DPI" }); Add(dpi); Add(autoCmyk); Add(append);
 Add(new TextBlock { Text="Converter", FontWeight=FontWeights.Bold });
 var importModes=new Grid();
 importModes.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(1,GridUnitType.Star) });
 importModes.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(1,GridUnitType.Star) });
 var pagingButton=new Button { Content=new TextBlock { Text="Convert + Import\nAuto Paging", Foreground=Brushes.Black, TextAlignment=TextAlignment.Center, TextWrapping=TextWrapping.Wrap }, Padding=new Thickness(4,6,4,6), Margin=new Thickness(0,0,2,0), ToolTip="One CorelDRAW page per PDF page." };
 var stackedButton=new Button { Content=new TextBlock { Text="Convert as Canvas", Foreground=Brushes.Black, TextAlignment=TextAlignment.Center, TextWrapping=TextWrapping.Wrap }, Padding=new Thickness(4,6,4,6), Margin=new Thickness(2,0,0,0), ToolTip="Import separate bitmap objects directly onto the active page; no new document or page. Append setting is ignored." };
 pagingButton.Click+=async(s,e)=>await Run(true,false);
 stackedButton.Click+=async(s,e)=>await Run(true,true);
 Grid.SetColumn(pagingButton,0); Grid.SetColumn(stackedButton,1);
 importModes.Children.Add(pagingButton); importModes.Children.Add(stackedButton); Add(importModes);
 Button("Convert Only",async(s,e)=>await Run(false));
 Add(new TextBlock { Text="VECTOR / EXPERIMENTAL", FontWeight=FontWeights.Bold });
 Button("Import PDF as editable vector…",async(s,e)=>await RunVector());
 Add(new TextBlock { Text="New document only. Smart vector / transparent image recovery. Text may become curves. DPI applies to recovered effects; Append applies to PNG only.",TextWrapping=TextWrapping.Wrap });
 Button("Open Output Folder",(s,e)=>{if(Directory.Exists(folder)) Process.Start(new ProcessStartInfo(folder){UseShellExecute=true});}); Add(progress);
 var terminalPanel=new StackPanel();
 log.Background=new SolidColorBrush(Color.FromRgb(10,16,25)); log.Foreground=new SolidColorBrush(Color.FromRgb(167,243,208));
 log.BorderBrush=new SolidColorBrush(Color.FromRgb(51,65,85)); log.FontFamily=new FontFamily("Consolas"); log.FontSize=11; log.Padding=new Thickness(8); log.MaxHeight=180;
 var terminalHeader=new DockPanel();
 var clearLog=new Button { Content="Clear", Padding=new Thickness(8,2,8,2), ToolTip="Clear visible log only; disk history is preserved." };
 clearLog.Click+=(s,e)=>log.Clear(); DockPanel.SetDock(clearLog,Dock.Right); terminalHeader.Children.Add(clearLog);
 terminalHeader.Children.Add(new TextBlock { Text="Terminal", FontWeight=FontWeights.Bold, VerticalAlignment=VerticalAlignment.Center });
 terminalPanel.Children.Add(terminalHeader); terminalPanel.Children.Add(new TextBlock { Text="Auto-clear on new operation | History saved", FontSize=10, Foreground=Brushes.LightSlateGray, TextWrapping=TextWrapping.Wrap, Margin=new Thickness(0,3,0,5) });
 terminalPanel.Children.Add(log); Add(terminalPanel); Say("Docker ready. v0.5.3 | 2 PNG import layouts | Auto CMYK | smart SVG / alpha experimental | Native startup host | typed bitmap verification | RAM advisory only.");
 }
 void Add(FrameworkElement e){e.Margin=new Thickness(0,5,0,5);panel.Children.Add(e);}
 void Button(string label,RoutedEventHandler action){var b=new Button { Content=label,Padding=new Thickness(6) };b.Click+=action;Add(b);}
 void Say(string s){if(log.Text.Length>24000)log.Clear();log.AppendText(DateTime.Now.ToString("HH:mm:ss ")+s+Environment.NewLine);log.ScrollToEnd();try { var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"larmPDF");Directory.CreateDirectory(dir);File.AppendAllText(Path.Combine(dir,"addon.log"),DateTime.Now.ToString("s")+" "+s+Environment.NewLine); }catch(IOException){}catch(UnauthorizedAccessException){} }
 async Task RunVector(){
 if(!File.Exists(path.Text)||!Path.GetExtension(path.Text).Equals(".pdf",StringComparison.OrdinalIgnoreCase)){Say("Select a PDF first.");return;}
 if(MessageBox.Show("Recover editable vector and transparent images into a separate CorelDRAW document? Text may become curves. Scanned artwork remains bitmap. Existing documents are not modified.","larmPDF Vector (Experimental)",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
 int vectorDpi; if(!int.TryParse(dpi.Text,out vectorDpi)||vectorDpi<1){Say("Enter positive integer DPI.");return;}
 string source=path.Text; bool cmyk=autoCmyk.IsChecked==true; int cmykWarnings=0; string temp=null; VGCore.Document opened=null;
 log.Clear(); Say("New operation started."); panel.IsEnabled=false;progress.Value=0;progress.IsIndeterminate=true;folder=null;
 try{
 string worker=Path.Combine(Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location),"engine","larmPDF.RenderWorker.exe");
 if(!File.Exists(worker))throw new FileNotFoundException("PDF worker missing",worker);
 temp=Path.GetTempFileName(); string handoff=temp;
 Say("VECTOR | Inspecting PDF (no raster rendering)");
 int code=await Task.Run(()=>{using(var p=Process.Start(new ProcessStartInfo(worker,"--vector-inspect \""+source+"\" \""+handoff+"\""){UseShellExecute=false,CreateNoWindow=true})){p.WaitForExit();return p.ExitCode;}});
 var lines=File.ReadAllLines(temp);if(code!=0||lines.Length<4||lines[0]!="OK")throw new Exception(string.Join("\n",lines));
 folder=lines[1];int count=int.Parse(lines[2],CultureInfo.InvariantCulture);string snapshot=lines[3];
 if(count<1||lines.Length!=count+4||!File.Exists(snapshot))throw new Exception("Incomplete vector preflight");
 Say("VECTOR | Source pages: "+count+" | Verified page PDF files. SVG conversion.");
 // Validate the complete handoff before creating a document.
 for(int i=1;i<=count;i++){
 var f=lines[i+3].Split('\t');double w,h;
 if(f.Length!=3||!double.TryParse(f[0],NumberStyles.Float,CultureInfo.InvariantCulture,out w)||!double.TryParse(f[1],NumberStyles.Float,CultureInfo.InvariantCulture,out h)||double.IsNaN(w)||double.IsNaN(h)||double.IsInfinity(w)||double.IsInfinity(h)||w<=0||h<=0||!File.Exists(f[2]))throw new Exception("Invalid vector page handoff: "+i);
 }
 string inkscape=FindInkscape();
 if(inkscape==null)throw new Exception("Inkscape not found. Close CorelDRAW and run VECTOR-REQUIREMENTS.bat, or install Inkscape x64 manually.");
 string[] svgs=new string[count];
 for(int i=1;i<=count;i++){
 string pdf=lines[i+3].Split('\t')[2]; string svg=Path.Combine(folder,"vector-"+i.ToString("D3")+".svg");
 Say("SVG CONVERT page "+i+" / "+count);
 string svgReport=await Task.Run(()=>ConvertSvg(inkscape,pdf,svg,vectorDpi));svgs[i-1]=svg;Say("SVG verified: "+svg+" | "+svgReport);
 }
 opened=app.CreateDocument();if(opened==null||opened.Pages.Count!=1)throw new Exception("Could not create a clean target document");
 opened.Activate();progress.IsIndeterminate=false;progress.Maximum=count;
 int curves=0,texts=0,bitmaps=0,other=0;var originalUnit=opened.Unit;
 try{opened.Unit=cdrUnit.cdrPoint;
 for(int i=1;i<=count;i++){
 if(app.Documents.Count==0||!Object.ReferenceEquals((object)opened,(object)app.ActiveDocument))throw new Exception("Target document changed; stop vector import.");
 var f=lines[i+3].Split('\t');double w=double.Parse(f[0],CultureInfo.InvariantCulture),h=double.Parse(f[1],CultureInfo.InvariantCulture);
 if(i>opened.Pages.Count)opened.AddPagesEx(1,w,h);
 VGCore.Page page=opened.Pages[i];page.Activate();page.SetSize(w,h);
 if(page.Shapes.Count!=0)throw new Exception("Target page is not empty: "+i);
 VGCore.Layer layer=page.ActiveLayer;if(layer==null)throw new Exception("Target page layer unavailable");
 opened.ClearSelection();
 Say("SVG IMPORT page "+i+" / "+count+" | "+svgs[i-1]);
 var filter=layer.ImportEx(Path.GetFullPath(svgs[i-1]),VGCore.cdrFilter.cdrSVG);
 if(filter==null)throw new Exception("SVG import filter unavailable");
 filter.Finish();
 if(opened.Pages.Count!=i)throw new Exception("Unexpected pages created by SVG filter; inspect partial document.");
 if(Math.Abs((double)page.SizeWidth-w)>.5||Math.Abs((double)page.SizeHeight-h)>.5)throw new Exception("SVG page "+i+" size mismatch; artwork left unchanged.");
 int c=0,t=0,b=0,o=0;for(int j=1;j<=page.Shapes.Count;j++) CountVectorShape(page.Shapes[j],ref c,ref t,ref b,ref o);
 if(c+t+b+o==0)throw new Exception("No imported objects on page "+i+" (blank source, cancellation or filter failure); inspect document.");
 if(cmyk){int converted=0; for(int j=1;j<=layer.Shapes.Count;j++) ConvertShapeColors(layer.Shapes[j],ref converted,ref cmykWarnings); Say("CMYK page "+i+" | checked colors/bitmaps="+converted+" | cumulative warnings="+cmykWarnings);}
 else Say("CMYK OFF | imported color modes unchanged");
 curves+=c;texts+=t;bitmaps+=b;other+=o;
 Say("VECTOR page "+i+" / "+count+" | curves="+c+" text="+t+" bitmap="+b+" other="+o+" | page size verified; placement requires review");progress.Value=i;
 }
 }finally{opened.Unit=originalUnit;}
 if(opened.Pages.Count!=count)throw new Exception("Final vector page count mismatch");
 string result=(curves+texts>0?"EDITABLE_CURVES_OR_TEXT_DETECTED":(other>0?"OTHER_OBJECTS_PRESENT_REVIEW_REQUIRED":(bitmaps>0?"BITMAP_ONLY":"NO_OBJECTS")));
 string report="VECTOR_IMPORT_COMPLETED | "+result+" | pages="+count+" curves="+curves+" text="+texts+" bitmap="+bitmaps+" other="+other+" | Auto CMYK="+(cmyk?(cmykWarnings==0?"supported colors checked; complex colors require review":"PARTIAL; warnings="+cmykWarnings):"OFF")+" | visual fidelity NOT verified";
 File.WriteAllText(Path.Combine(folder,"vector-import.log"),report);Say(report);Say("Review artwork and save as CDR manually. Source PDF unchanged.");
 }catch(Exception ex){Say("VECTOR ERROR: "+ex);if(opened!=null)Say("Inspect the new partial document before retrying. No automatic save or deletion performed. Try File > Import (Ctrl+I) with the retained SVG to test the SVG filter.");if(Directory.Exists(folder)){try{File.AppendAllText(Path.Combine(folder,"vector-import.log"),ex+Environment.NewLine);}catch{}}}
 finally{progress.IsIndeterminate=false;panel.IsEnabled=true;if(temp!=null){try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}}
 }
 static string FindInkscape(){
 foreach(string root in new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs")}){
 foreach(string rel in new[]{@"Inkscape\bin\inkscape.com",@"Inkscape\bin\inkscape.exe",@"Inkscape\inkscape.exe"}){string f=Path.Combine(root,rel);if(File.Exists(f))return f;}}
 return null;
 }
 static string RunSvgTool(string engine,string args){
 using(var p=Process.Start(new ProcessStartInfo(engine,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true})){
 if(p==null)throw new IOException("Inkscape did not start");
 var err=p.StandardError.ReadToEndAsync();var output=p.StandardOutput.ReadToEndAsync();
 if(!p.WaitForExit(300000)){try{p.Kill();p.WaitForExit();}catch{}throw new TimeoutException("Inkscape timed out; intermediate files retained.");}
 string detail=err.GetAwaiter().GetResult()+output.GetAwaiter().GetResult();if(p.ExitCode!=0)throw new IOException("Inkscape exit "+p.ExitCode+": "+detail);return detail;}
 }
 static int InspectSvg(string svg,out string geometry){
 if(!File.Exists(svg)||new FileInfo(svg).Length==0)throw new IOException("SVG missing or empty: "+svg);
 var settings=new System.Xml.XmlReaderSettings{DtdProcessing=System.Xml.DtdProcessing.Prohibit,XmlResolver=null};
 var xml=new System.Xml.XmlDocument{XmlResolver=null};using(var reader=System.Xml.XmlReader.Create(svg,settings))xml.Load(reader);
 var root=xml.DocumentElement;if(root==null||root.LocalName!="svg"||root.NamespaceURI!="http://www.w3.org/2000/svg")throw new IOException("Invalid SVG root");
 geometry=root.GetAttribute("width")+"|"+root.GetAttribute("height")+"|"+root.GetAttribute("viewBox");
 if(string.IsNullOrWhiteSpace(root.GetAttribute("width"))||string.IsNullOrWhiteSpace(root.GetAttribute("height"))||string.IsNullOrWhiteSpace(root.GetAttribute("viewBox")))throw new IOException("SVG page geometry missing");
 // Only count displayed references; unused definitions may legitimately remain.
 var visibleUses=xml.SelectNodes("//*[local-name()='use' and not(ancestor::*[local-name()='defs' or local-name()='clipPath' or local-name()='mask' or local-name()='pattern' or local-name()='symbol'])]");
 return visibleUses.Count;
 }
 static string ConvertSvg(string engine,string pdf,string svg,int dpi){
 string raw=Path.Combine(Path.GetDirectoryName(svg),Path.GetFileNameWithoutExtension(svg)+"-raw.svg");
 string first=RunSvgTool(engine,"\""+pdf+"\" --pdf-poppler --export-text-to-path --export-plain-svg --export-filename=\""+raw+"\"");
 string before,after;int original=InspectSvg(raw,out before);
 string second=RunSvgTool(engine,"\""+raw+"\" --actions=\"select-all;clone-unlink-recursively\" --export-text-to-path --export-plain-svg --export-filename=\""+svg+"\"");
 File.WriteAllText(Path.ChangeExtension(svg,".conversion.log"),first+Environment.NewLine+second);
 int remaining=InspectSvg(svg,out after);
 if(before!=after)throw new IOException("SVG page geometry changed during normalization; raw SVG retained.");
 if(remaining>0)throw new IOException("SVG normalization left "+remaining+" visible clones; raw and normalized SVG retained. Use Inkscape 1.4+.");
 return "visible clones "+original+" -> "+remaining+"; original SVG page geometry preserved; "+RecoverAlpha(engine,svg,dpi);
 }

 static bool NeutralGroup(System.Xml.XmlElement e){
 if(e.LocalName!="g")return false;
 foreach(System.Xml.XmlAttribute a in e.Attributes)if(a.Name!="id"&&a.Name!="fill"&&a.Name!="fill-opacity"&&a.Name!="stroke"&&a.Name!="stroke-opacity")return false;
 return true;
 }
 static bool ImageBranch(System.Xml.XmlElement e){
 if(e.LocalName!="g"&&e.LocalName!="image")return false;
 foreach(System.Xml.XmlNode n in e.SelectNodes(".//*"))if(n.LocalName!="g"&&n.LocalName!="image"&&n.LocalName!="title"&&n.LocalName!="desc")return false;
 return e.LocalName=="image"||e.SelectNodes(".//*[local-name()='image']").Count>0;
 }
 static bool HasMask(System.Xml.XmlElement e){
 if(e.HasAttribute("mask")||e.HasAttribute("clip-path")||e.GetAttribute("style").Contains("mask:")||e.GetAttribute("style").Contains("clip-path:"))return true;
 foreach(System.Xml.XmlElement n in e.SelectNodes(".//*[@mask or @clip-path or @style]"))if(n.HasAttribute("mask")||n.HasAttribute("clip-path")||n.GetAttribute("style").Contains("mask:")||n.GetAttribute("style").Contains("clip-path:"))return true;
 return false;
 }
 static void FindAlphaBranches(System.Xml.XmlElement parent,System.Collections.Generic.List<System.Xml.XmlElement> result){
 foreach(System.Xml.XmlNode n in parent.ChildNodes){var e=n as System.Xml.XmlElement;if(e==null)continue;
 if(ImageBranch(e)&&HasMask(e)&&!string.IsNullOrEmpty(e.GetAttribute("id")))result.Add(e);
 else if(NeutralGroup(e))FindAlphaBranches(e,result);
 }
 }
 static double Number(string s){return double.Parse(s,CultureInfo.InvariantCulture);}
 static string N(double x){return x.ToString("R",CultureInfo.InvariantCulture);}
 static string RecoverAlpha(string engine,string svg,int dpi){
 var xml=new System.Xml.XmlDocument{XmlResolver=null};var settings=new System.Xml.XmlReaderSettings{DtdProcessing=System.Xml.DtdProcessing.Prohibit,XmlResolver=null};using(var reader=System.Xml.XmlReader.Create(svg,settings))xml.Load(reader);
 var root=xml.DocumentElement; if(xml.SelectNodes("//*[local-name()='style']").Count>0)return "alpha recovery skipped: global stylesheet"; var candidates=new System.Collections.Generic.List<System.Xml.XmlElement>();FindAlphaBranches(root,candidates);
 if(candidates.Count==0)return "no isolated masked image branches; original embedded raster retained";
 // Root coordinate mapping is safe only with matching aspect ratio and no root-level effects.
 foreach(System.Xml.XmlAttribute a in root.Attributes)if(a.LocalName=="transform"||a.LocalName=="style"||a.LocalName=="mask"||a.LocalName=="clip-path"||a.LocalName=="filter"||a.LocalName=="opacity")return "alpha recovery skipped: root effects";
 var vb=root.GetAttribute("viewBox").Split(new[]{' ',',','\t','\r','\n'},StringSplitOptions.RemoveEmptyEntries);if(vb.Length!=4)return "alpha recovery skipped: unsupported viewBox";
 double vx=Number(vb[0]),vy=Number(vb[1]),vw=Number(vb[2]),vh=Number(vb[3]);if(vw<=0||vh<=0)return "alpha recovery skipped: invalid viewBox";
 string backup=Path.Combine(Path.GetDirectoryName(svg),Path.GetFileNameWithoutExtension(svg)+"-pre-alpha.svg");File.Copy(svg,backup,true);
 string query;try{query=RunSvgTool(engine,"\""+backup+"\" --query-all");}catch(Exception ex){return "alpha recovery skipped: "+ex.Message;}
 int done=0,skipped=0;var notes=new System.Text.StringBuilder();
 foreach(var e in candidates){try{
 string id=e.GetAttribute("id");if(!System.Text.RegularExpressions.Regex.IsMatch(id,"^[A-Za-z_][A-Za-z0-9_.-]*$"))throw new IOException("unsupported SVG identifier");
 string branch=e.OuterXml;if(branch.Contains("mix-blend-mode")||branch.Contains("filter=")||branch.Contains("filter:")||branch.Contains("isolation:")||branch.Contains("class="))throw new IOException("dependent effect or stylesheet");
 // Query visual bounds in CSS pixels. Preserve at least original image pixel density for isolated branches.
 double bw=0,bh=0;foreach(string line in query.Split('\n')){var q=line.Trim().Split(',');if(q.Length==5&&q[0]==id){bw=Number(q[3]);bh=Number(q[4]);break;}}
 if(bw<=0||bh<=0)throw new IOException("missing image bounds");
 double chosen=dpi;var images=new System.Collections.Generic.List<System.Xml.XmlElement>();if(e.LocalName=="image")images.Add(e);foreach(System.Xml.XmlElement im in e.SelectNodes(".//*[local-name()='image']"))images.Add(im);
 // Multiple overlapping images need more detailed per-image geometry; retain original SVG.
 if(images.Count!=1)throw new IOException("multiple images in branch");
 var image=images[0];string href=image.GetAttribute("href","http://www.w3.org/1999/xlink");if(href.Length==0)href=image.GetAttribute("href");int comma=href.IndexOf(',');if(!href.StartsWith("data:image/",StringComparison.OrdinalIgnoreCase)||comma<0||!href.Substring(0,comma).EndsWith(";base64",StringComparison.OrdinalIgnoreCase))throw new IOException("image is not embedded");
 using(var ms=new MemoryStream(Convert.FromBase64String(href.Substring(comma+1)))){var frame=System.Windows.Media.Imaging.BitmapFrame.Create(ms,System.Windows.Media.Imaging.BitmapCreateOptions.DelayCreation,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);chosen=Math.Max(chosen,96*Math.Max(frame.PixelWidth/bw,frame.PixelHeight/bh));}
 if(double.IsNaN(chosen)||double.IsInfinity(chosen)||chosen>int.MaxValue)throw new IOException("invalid recovery resolution");
 string png=Path.Combine(Path.GetDirectoryName(svg),Path.GetFileNameWithoutExtension(svg)+"-alpha-"+(done+skipped+1).ToString("D3")+".png");
 RunSvgTool(engine,"\""+backup+"\" --export-id="+id+" --export-id-only --export-area-page --export-background-opacity=0 --export-dpi="+N(Math.Ceiling(chosen))+" --export-filename=\""+png+"\"");
 System.Windows.Media.Imaging.BitmapSource bitmap;using(var fs=File.OpenRead(png)){bitmap=System.Windows.Media.Imaging.BitmapFrame.Create(fs,System.Windows.Media.Imaging.BitmapCreateOptions.None,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);}
 int pw=bitmap.PixelWidth,ph=bitmap.PixelHeight;if(pw<1||ph<1||Math.Abs((double)pw/ph-vw/vh)>2.0/Math.Min(pw,ph))throw new IOException("page geometry mismatch");
 var bgra=new System.Windows.Media.Imaging.FormatConvertedBitmap(bitmap,PixelFormats.Bgra32,null,0);int stride=checked(pw*4);byte[] row=new byte[stride];int left=pw,right=-1,top=ph,bottom=-1;bool transparent=false;
 for(int y=0;y<ph;y++){bgra.CopyPixels(new Int32Rect(0,y,pw,1),row,stride,0);for(int x=0;x<pw;x++){byte a=row[x*4+3];if(a<255)transparent=true;if(a!=0){left=Math.Min(left,x);right=Math.Max(right,x);top=Math.Min(top,y);bottom=Math.Max(bottom,y);}}}
 if(right<left||!transparent)throw new IOException("no usable transparent pixels");int cw=right-left+1,ch=bottom-top+1;
 var cropped=new System.Windows.Media.Imaging.CroppedBitmap(bgra,new Int32Rect(left,top,cw,ch));var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(cropped));byte[] bytes;using(var ms=new MemoryStream()){encoder.Save(ms);bytes=ms.ToArray();}
 string croppedFile=Path.ChangeExtension(png,".cropped.png");File.WriteAllBytes(croppedFile,bytes);
 var replacement=xml.CreateElement("image",root.NamespaceURI);replacement.SetAttribute("id",id);replacement.SetAttribute("x",N(vx+left*vw/pw));replacement.SetAttribute("y",N(vy+top*vh/ph));replacement.SetAttribute("width",N(cw*vw/pw));replacement.SetAttribute("height",N(ch*vh/ph));replacement.SetAttribute("preserveAspectRatio","none");var link=xml.CreateAttribute("xlink","href","http://www.w3.org/1999/xlink");link.Value="data:image/png;base64,"+Convert.ToBase64String(bytes);replacement.Attributes.Append(link);e.ParentNode.ReplaceChild(replacement,e);done++;notes.AppendLine(id+" | "+cw+"x"+ch+" | "+N(Math.Ceiling(chosen))+" DPI");
 }catch(Exception ex){skipped++;notes.AppendLine("Retained original branch: "+e.GetAttribute("id")+" | "+ex.Message);}}
 if(done>0){string stage=svg+".tmp";xml.Save(stage);string geom;InspectSvg(stage,out geom);File.Replace(stage,svg,null);}
 File.WriteAllText(Path.ChangeExtension(svg,".alpha.log"),notes.ToString());return "isolated alpha branches recovered="+done+" retained="+skipped+"; Corel visual review required";
 }
 static void ConvertBitmapColor(VGCore.Shape shape){
 if((int)shape.Bitmap.Mode!=(int)VGCore.cdrImageType.cdrCMYKColorImage)shape.Bitmap.ConvertTo(VGCore.cdrImageType.cdrCMYKColorImage);
 if((int)shape.Bitmap.Mode!=(int)VGCore.cdrImageType.cdrCMYKColorImage)throw new IOException("Bitmap did not become CMYK");
 }
 static void ConvertColor(VGCore.Color color){
 if((int)color.Type!=(int)VGCore.cdrColorType.cdrColorCMYK)color.ConvertToCMYK();
 if((int)color.Type!=(int)VGCore.cdrColorType.cdrColorCMYK)throw new IOException("Color did not become CMYK");
 }
 void ConvertShapeColors(VGCore.Shape shape,ref int converted,ref int warnings){
 try{
 int type=(int)shape.Type;
 if(type==(int)cdrShapeType.cdrGroupShape){for(int j=1;j<=shape.Shapes.Count;j++)ConvertShapeColors(shape.Shapes[j],ref converted,ref warnings);}
 else if(type==(int)cdrShapeType.cdrBitmapShape){ConvertBitmapColor(shape);converted++;}
 else{
 var fill=shape.Fill;int ft=(int)fill.Type;
 if(ft==(int)VGCore.cdrFillType.cdrUniformFill){ConvertColor(fill.UniformColor);converted++;}
 else if(ft==(int)VGCore.cdrFillType.cdrFountainFill){var fountain=fill.Fountain;ConvertColor(fountain.StartColor);ConvertColor(fountain.EndColor);converted+=2;for(int j=1;j<=fountain.Colors.Count;j++){ConvertColor(fountain.Colors[j].Color);converted++;}}
 else if(ft!=(int)VGCore.cdrFillType.cdrNoFill){warnings++;Say("CMYK WARNING: unsupported complex fill type "+ft);}
 if((int)shape.Outline.Type!=(int)VGCore.cdrOutlineType.cdrNoOutline){ConvertColor(shape.Outline.Color);converted++;}
 if(type==(int)cdrShapeType.cdrTextShape){warnings++;Say("CMYK WARNING: text runs require manual color review");}
 }
 var clip=shape.PowerClip;if(clip!=null){for(int j=1;j<=clip.Shapes.Count;j++)ConvertShapeColors(clip.Shapes[j],ref converted,ref warnings);}
 }catch(Exception ex){warnings++;Say("CMYK WARNING: "+ex.Message);}
 }
 static void CountVectorShape(VGCore.Shape shape,ref int curves,ref int texts,ref int bitmaps,ref int other){
 int type=(int)shape.Type;
 if(type==(int)cdrShapeType.cdrGroupShape){for(int j=1;j<=shape.Shapes.Count;j++)CountVectorShape(shape.Shapes[j],ref curves,ref texts,ref bitmaps,ref other);}
 else if(type==(int)cdrShapeType.cdrCurveShape)curves++;
 else if(type==(int)cdrShapeType.cdrTextShape)texts++;
 else if(type==(int)cdrShapeType.cdrBitmapShape)bitmaps++;
 else other++;
 }
 static bool SameComObject(object a,object b){
 if(Object.ReferenceEquals(a,b))return true;
 if(a==null||b==null)return false;
 IntPtr pa=IntPtr.Zero,pb=IntPtr.Zero;
 try{pa=System.Runtime.InteropServices.Marshal.GetIUnknownForObject(a);pb=System.Runtime.InteropServices.Marshal.GetIUnknownForObject(b);return pa==pb;}
 finally{if(pa!=IntPtr.Zero)System.Runtime.InteropServices.Marshal.Release(pa);if(pb!=IntPtr.Zero)System.Runtime.InteropServices.Marshal.Release(pb);}
 }
 static bool CanvasLayerUsable(VGCore.Layer layer){return layer!=null && layer.Visible && layer.Editable && !layer.IsDesktopLayer && !layer.IsGridLayer && !layer.IsGuidesLayer && !layer.Master;}
 async Task Run(bool import,bool stacked=false){
 int resolution; if(!File.Exists(path.Text)||!int.TryParse(dpi.Text,out resolution)||resolution<1){Say("Select PDF and enter positive integer DPI.");return;}
 var source=path.Text; bool cmyk=autoCmyk.IsChecked==true; bool add=!stacked && append.IsChecked==true; VGCore.Document doc=null; VGCore.Page canvasPage=null; VGCore.Layer canvasLayer=null;
 try{
 if(import&&stacked){
 if(app.Documents.Count==0){Say("Open a CorelDRAW document and select a canvas first.");return;}
 doc=app.ActiveDocument;canvasPage=doc.ActivePage;
 if(canvasPage==null){Say("Active canvas unavailable.");return;}
 }
 if(import&&add){
 if(app.Documents.Count==0){Say("No active document.");return;}
 string prompt="Append new pages to active document? Existing pages stay unchanged.";
 if(MessageBox.Show(prompt,"larmPDF",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
 doc=app.ActiveDocument;
 }
 }catch(Exception ex){Say("TARGET ERROR: "+ex);return;}
 folder=null; string temp=Path.GetTempFileName();log.Clear(); Say("New operation started."); panel.IsEnabled=false;progress.Value=0;progress.IsIndeterminate=true;
 try{
 string worker=Path.Combine(Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location),"engine","larmPDF.RenderWorker.exe");
 if(!File.Exists(worker))throw new FileNotFoundException("PDF worker missing",worker); Say("Rendering PDF… RAM estimates are advisory; DPI unchanged.");
 int code=await Task.Run(()=>{using(var p=Process.Start(new ProcessStartInfo(worker,"\""+source+"\" "+resolution+" \""+temp+"\""){UseShellExecute=false,CreateNoWindow=true})){p.WaitForExit();return p.ExitCode;}});
 var lines=File.ReadAllLines(temp);if(code!=0||lines.Length<3||lines[0]!="OK")throw new Exception(string.Join("\n",lines));
 folder=lines[1];int count=int.Parse(lines[2],CultureInfo.InvariantCulture);if(count<1||lines.Length!=count+3)throw new Exception("Incomplete render handoff");
 for(int i=0;i<count;i++){var f=lines[i+3].Split('\t');if(f.Length!=3||!File.Exists(f[2]))throw new Exception("Missing PNG");}
 Say("Verified PNGs: "+count);progress.IsIndeterminate=false;progress.Maximum=count;
 if(!import){progress.Value=count;Say("Conversion complete. PNGs retained: "+folder+" | Auto CMYK applies to CorelDRAW import only.");return;}
 if(add && (app.Documents.Count==0 || !SameComObject(doc,app.ActiveDocument)))throw new Exception("Active document changed during rendering; PNGs retained.");
 if(!add&&!stacked)doc=app.CreateDocument();
 // Resolve the live canvas only after rendering, like a direct image import.
 if(stacked){
 if(app.Documents.Count==0)throw new Exception("No active document after rendering; PNGs retained: "+folder);
 var liveDoc=app.ActiveDocument;
 if(!SameComObject(doc,liveDoc))throw new Exception("Active document changed during rendering; PNGs retained: "+folder);
 doc=liveDoc;
 canvasPage=doc.ActivePage;
 if(canvasPage==null)throw new Exception("No active canvas after rendering; PNGs retained: "+folder);
 Say("CANVAS | resolved current page after rendering: "+canvasPage.Index);
 canvasLayer=canvasPage.ActiveLayer;
 if(!CanvasLayerUsable(canvasLayer)){
 canvasLayer=null;
 for(int j=1;j<=canvasPage.Layers.Count;j++){var candidate=canvasPage.Layers[j];if(CanvasLayerUsable(candidate)){canvasLayer=candidate;break;}}
 }
 if(canvasLayer==null)throw new Exception("No visible editable artwork layer on active page. Unlock or show an artwork layer and retry.");
 canvasLayer.Activate();
 Say("CANVAS TARGET | page="+canvasPage.Index+" | layer="+canvasLayer.Name+" | existing pages="+doc.Pages.Count);
 }
 if(!stacked)doc.Activate();
 int offset=(add||stacked)?(int)doc.Pages.Count:0;
 int initialShapes=stacked?canvasLayer.Shapes.Count:0;
 if(!add&&!stacked && doc.Pages.Count!=1)throw new Exception("Unexpected new document pages");
 var unit=doc.Unit;var reference=doc.ReferencePoint;
 // Keep page names independent of import order; new objects are tagged only after verification.
 const string stackShapePrefix="larmPDF.Stack.Page.";

 try{doc.Unit=cdrUnit.cdrPoint;doc.ReferencePoint=cdrReferencePoint.cdrCenter;
 for(int i=1;i<=count;i++){
 var f=lines[i+2].Split('\t');double w=double.Parse(f[0],CultureInfo.InvariantCulture),h=double.Parse(f[1],CultureInfo.InvariantCulture);
 if(double.IsNaN(w)||double.IsNaN(h)||double.IsInfinity(w)||double.IsInfinity(h)||w<=0||h<=0)throw new Exception("Invalid PDF page geometry "+i);
 VGCore.Page page;
 double targetWidth=w,targetHeight=h;
 if(stacked){
   page=canvasPage;
   targetWidth=(double)page.SizeWidth;targetHeight=(double)page.SizeHeight;
 }else{
   if(offset+i>doc.Pages.Count)doc.AddPagesEx(1,w,h);
   page=doc.Pages[offset+i];page.Activate();page.SetSize(w,h);
 }
 if(Math.Abs((double)page.SizeWidth-targetWidth)>.1||Math.Abs((double)page.SizeHeight-targetHeight)>.1)throw new Exception("Target page size mismatch");
 // Use the same early-bound VGCore import call as the working JXL Docker.
 VGCore.Layer layer=stacked?canvasLayer:page.ActiveLayer;
 if(layer==null)throw new Exception("Target page has no active layer");
 int before=layer.Shapes.Count;
 if(stacked?before!=initialShapes+i-1:before!=0)throw new Exception("Target layer has unexpected objects; stop before modifying them");
 var existing=new System.Collections.Generic.HashSet<string>();
 if(stacked)for(int j=1;j<=before;j++)existing.Add(Convert.ToString(layer.Shapes[j].StaticID,CultureInfo.InvariantCulture));
 string pngPath=Path.GetFullPath(f[2]);if(!File.Exists(pngPath))throw new FileNotFoundException("Verified PNG missing",pngPath);
 doc.ClearSelection();
 Say("IMPORT page "+i+" | "+(stacked?"ACTIVE CANVAS":"AUTO PAGING")+" | typed VGCore.Layer.ImportEx | "+pngPath);
 var filter=layer.ImportEx(pngPath,VGCore.cdrFilter.cdrPNG);
 if(filter==null)throw new Exception("PNG import filter unavailable");
 filter.Finish();
 int after=layer.Shapes.Count;Say("Corel objects: "+before+" -> "+after);
 if(after!=before+1)throw new Exception("Import count mismatch");
 VGCore.Shape shape=null;
 if(stacked){
   // CorelDRAW may insert imported shapes at the front or back of the layer.
   // Identify the new bitmap by stable document shape IDs, not COM wrapper references.
   for(int j=1;j<=after;j++){
     VGCore.Shape candidate=layer.Shapes[j];
     if(!existing.Contains(Convert.ToString(candidate.StaticID,CultureInfo.InvariantCulture))){
       if(shape!=null)throw new Exception("Multiple untagged Corel objects; stacked import stopped");
       shape=candidate;
     }
   }
   if(shape==null)throw new Exception("Could not identify the newly imported bitmap");
 }else shape=layer.Shapes[1];
 int actualType=(int)shape.Type; int expectedType=(int)cdrShapeType.cdrBitmapShape;
 Say("Bitmap type: "+actualType+" | expected: "+expectedType);
 if(actualType!=expectedType)throw new Exception("Imported object is not a bitmap: "+actualType);
 double ratio=(double)shape.SizeWidth/(double)shape.SizeHeight;
 if(double.IsNaN(ratio)||double.IsInfinity(ratio)||ratio<=0)throw new Exception("Invalid imported bitmap aspect ratio");
 double fitW=stacked?w:Math.Min(targetWidth,targetHeight*ratio),fitH=fitW/ratio;
 if(stacked){fitW=Math.Min(w,h*ratio);fitH=fitW/ratio;}
 shape.SetSize(fitW,fitH);shape.CenterX=page.CenterX;shape.CenterY=page.CenterY;
 if(cmyk){ConvertBitmapColor(shape);Say("CMYK page "+i+" | bitmap mode verified");}else Say("CMYK OFF | imported bitmap mode unchanged");
 if(Math.Abs((double)shape.SizeWidth-fitW)>.1||Math.Abs((double)shape.SizeHeight-fitH)>.1||Math.Abs((double)shape.CenterX-(double)page.CenterX)>.1||Math.Abs((double)shape.CenterY-(double)page.CenterY)>.1)throw new Exception("Bitmap bounds mismatch");
 if(stacked){shape.Name=stackShapePrefix+i.ToString("D4",CultureInfo.InvariantCulture);shape.CreateSelection();}
 Say("PASS page "+i+" / "+count+" | "+(stacked?"stacked layer":"individual page")+" | verified size "+fitW.ToString("F2",CultureInfo.InvariantCulture)+" x "+fitH.ToString("F2",CultureInfo.InvariantCulture)+" pt");
 File.AppendAllText(Path.Combine(folder,"corel-import.log"),"PASS PDF page "+i+" | layout="+(stacked?"canvas":"paging")+Environment.NewLine);progress.Value=i;
 }
 int expectedPages=offset+(stacked?0:count);
 if(doc.Pages.Count!=expectedPages)throw new Exception("Final page count mismatch");
 if(stacked && canvasLayer.Shapes.Count!=initialShapes+count)throw new Exception("Final stacked object count mismatch");
 Say("Import complete. "+count+" PDF pages -> "+(stacked?"existing CorelDRAW canvas with "+count+" overlaid bitmap objects":count+" CorelDRAW pages")+".");
 File.AppendAllText(Path.Combine(folder,"corel-import.log"),"IMPORT_VERIFIED "+count+" PDF pages | layout="+(stacked?"canvas":"paging")+" | new_pages="+(stacked?0:count)+Environment.NewLine);
 }finally{doc.Unit=unit;doc.ReferencePoint=reference;}
 }catch(Exception ex){Say("ERROR: "+ex.ToString()); if(import && doc!=null) Say("Inspect the target document before retrying: imported objects or partial pages may remain.");if(Directory.Exists(folder))File.AppendAllText(Path.Combine(folder,"corel-import.log"),ex+Environment.NewLine);}finally{progress.IsIndeterminate=false;panel.IsEnabled=true;File.Delete(temp);}
 }
}
}
