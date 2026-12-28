namespace CelloManager.UI.Pages;

public partial class Dashboard
{
    private const string FoilIcon = "data:image/svg+xml,%3Csvg%20xmlns%3D%22http%3A%2F%2Fwww.w3.org%2F2000%2Fsvg%22%20width%3D%22150%22%20height%3D%22150%22%20viewBox%3D%220%200%20512%20512%22%3E%3Cdefs%3E" +
                                    "%3ClinearGradient%20id%3D%22g%22%20x1%3D%220%25%22%20y1%3D%220%25%22%20x2%3D%220%25%22%20y2%3D%22100%25%22%3E%3Cstop%20offset%3D%220%25%22%20stop-color%3D%22%23e69c45%2" +
                                    "2%2F%3E%3Cstop%20offset%3D%22100%25%22%20stop-color%3D%22%23c27a28%22%2F%3E%3C%2FlinearGradient%3E%3ClinearGradient%20id%3D%22c%22%20x1%3D%220%25%22%20y1%3D%220%25%22%2" +
                                    "0x2%3D%220%25%22%20y2%3D%22100%25%22%3E%3Cstop%20offset%3D%220%25%22%20stop-color%3D%22%23f5b96e%22%2F%3E%3Cstop%20offset%3D%22100%25%22%20stop-color%3D%22%23d98a32%22%" +
                                    "2F%3E%3C%2FlinearGradient%3E%3ClinearGradient%20id%3D%22b%22%20x1%3D%220%25%22%20y1%3D%220%25%22%20x2%3D%220%25%22%20y2%3D%22100%25%22%3E%3Cstop%20offset%3D%220%25%22%2" +
                                    "0stop-color%3D%22%238c5016%22%2F%3E%3Cstop%20offset%3D%22100%25%22%20stop-color%3D%22%23b26b24%22%2F%3E%3C%2FlinearGradient%3E%3ClinearGradient%20id%3D%22d%22%20x1%3D%2" +
                                    "20%25%22%20y1%3D%220%25%22%20x2%3D%22100%25%22%20y2%3D%220%25%22%3E%3Cstop%20offset%3D%220%25%22%20stop-color%3D%22%23a5e2e8%22%2F%3E%3Cstop%20offset%3D%2230%25%22%20st" +
                                    "op-color%3D%22%23d4f5f7%22%2F%3E%3Cstop%20offset%3D%2270%25%22%20stop-color%3D%22%23a5e2e8%22%2F%3E%3Cstop%20offset%3D%22100%25%22%20stop-color%3D%22%2372ccd4%22%2F%3E%" +
                                    "3C%2FlinearGradient%3E%3ClinearGradient%20id%3D%22e%22%20x1%3D%220%25%22%20y1%3D%220%25%22%20x2%3D%22100%25%22%20y2%3D%22100%25%22%3E%3Cstop%20offset%3D%220%25%22%20sto" +
                                    "p-color%3D%22%23d4f5f7%22%2F%3E%3Cstop%20offset%3D%2260%25%22%20stop-color%3D%22%2380d6de%22%2F%3E%3Cstop%20offset%3D%22100%25%22%20stop-color%3D%22%234aafb7%22%2F%3E%3" +
                                    "C%2FlinearGradient%3E%3ClinearGradient%20id%3D%22f%22%20x1%3D%220%25%22%20y1%3D%220%25%22%20x2%3D%220%25%22%20y2%3D%22100%25%22%3E%3Cstop%20offset%3D%220%25%22%20stop-c" +
                                    "olor%3D%22%238a6343%22%2F%3E%3Cstop%20offset%3D%22100%25%22%20stop-color%3D%22%23a67b56%22%2F%3E%3C%2FlinearGradient%3E%3ClinearGradient%20id%3D%22i%22%20x1%3D%220%25%2" +
                                    "2%20y1%3D%220%25%22%20x2%3D%220%25%22%20y2%3D%22100%25%22%3E%3Cstop%20offset%3D%220%25%22%20stop-color%3D%22%232ec4d3%22%2F%3E%3Cstop%20offset%3D%22100%25%22%20stop-col" +
                                    "or%3D%22%23149ba8%22%2F%3E%3C%2FlinearGradient%3E%3Cfilter%20id%3D%22a%22%20x%3D%22-10%25%22%20y%3D%22-10%25%22%20width%3D%22120%25%22%20height%3D%22120%25%22%3E%3CfeDr" +
                                    "opShadow%20dx%3D%220%22%20dy%3D%226%22%20stdDeviation%3D%226%22%20flood-color%3D%22%235c3b14%22%20flood-opacity%3D%22.18%22%2F%3E%3C%2Ffilter%3E%3Cfilter%20id%3D%22h%22" +
                                    "%20x%3D%22-20%25%22%20y%3D%22-20%25%22%20width%3D%22140%25%22%20height%3D%22140%25%22%3E%3CfeDropShadow%20dx%3D%220%22%20dy%3D%224%22%20stdDeviation%3D%224%22%20flood-c" +
                                    "olor%3D%22%230e4a51%22%20flood-opacity%3D%22.25%22%2F%3E%3C%2Ffilter%3E%3C%2Fdefs%3E%3Cg%20opacity%3D%22.85%22%20stroke%3D%22%23b2dfdb%22%3E%3Crect%20x%3D%2276%22%20y%3" +
                                    "D%2276%22%20width%3D%22360%22%20height%3D%22360%22%20rx%3D%2224%22%20fill%3D%22none%22%20stroke-width%3D%222%22%20opacity%3D%22.4%22%2F%3E%3Cpath%20stroke-width%3D%221." +
                                    "5%22%20opacity%3D%22.4%22%20d%3D%22M136%2076v360m60-360v360m60-360v360m60-360v360m60-360v360M76%20136h360M76%20196h360M76%20256h360M76%20316h360M76%20376h360%22%2F%3E%3" +
                                    "C%2Fg%3E%3Cg%20filter%3D%22url%28%23a%29%22%3E%3Cpath%20d%3D%22M115%20285h282v45H115Z%22%20fill%3D%22url%28%23b%29%22%20stroke%3D%22%23703e0f%22%20stroke-width%3D%223%2" +
                                    "2%20stroke-linejoin%3D%22round%22%2F%3E%3Cpath%20d%3D%22m115%20285-65-50%2035-55%2040%2060Z%22%20fill%3D%22url%28%23c%29%22%20stroke%3D%22%23703e0f%22%20stroke-width%3D" +
                                    "%223.5%22%20stroke-linejoin%3D%22round%22%2F%3E%3Cpath%20d%3D%22m397%20285%2065-50-35-55-40%2060Z%22%20fill%3D%22url%28%23c%29%22%20stroke%3D%22%23703e0f%22%20stroke-wi" +
                                    "dth%3D%223.5%22%20stroke-linejoin%3D%22round%22%2F%3E%3Cellipse%20cx%3D%22170%22%20cy%3D%22210%22%20rx%3D%2245%22%20ry%3D%2268%22%20fill%3D%22%234b9ea6%22%20opacity%3D%" +
                                    "22.4%22%2F%3E%3Cellipse%20cx%3D%22170%22%20cy%3D%22210%22%20rx%3D%2214%22%20ry%3D%2224%22%20fill%3D%22%23634125%22%20stroke%3D%22%23482f19%22%20stroke-width%3D%222%22%2" +
                                    "F%3E%3Cellipse%20cx%3D%22170%22%20cy%3D%22210%22%20rx%3D%229%22%20ry%3D%2216%22%20fill%3D%22%233d2510%22%2F%3E%3Cpath%20d%3D%22M170%20142h180a45%2068%200%200%201%200%20" +
                                    "136H170a45%2068%200%200%201%200-136Z%22%20fill%3D%22url%28%23d%29%22%20stroke%3D%22%2343959c%22%20stroke-width%3D%223%22%20stroke-linejoin%3D%22round%22%2F%3E%3Cellipse" +
                                    "%20cx%3D%22170%22%20cy%3D%22210%22%20rx%3D%2245%22%20ry%3D%2268%22%20fill%3D%22url%28%23e%29%22%20stroke%3D%22%2343959c%22%20stroke-width%3D%223%22%2F%3E%3Cellipse%20cx" +
                                    "%3D%22170%22%20cy%3D%22210%22%20rx%3D%2238%22%20ry%3D%2258%22%20fill%3D%22none%22%20stroke%3D%22%23fff%22%20stroke-width%3D%221.5%22%20opacity%3D%22.6%22%2F%3E%3Cellips" +
                                    "e%20cx%3D%22170%22%20cy%3D%22210%22%20rx%3D%2232%22%20ry%3D%2250%22%20fill%3D%22none%22%20stroke%3D%22%2352a4ab%22%20stroke-width%3D%222%22%20opacity%3D%22.8%22%2F%3E%3" +
                                    "Cellipse%20cx%3D%22170%22%20cy%3D%22210%22%20rx%3D%2226%22%20ry%3D%2242%22%20fill%3D%22none%22%20stroke%3D%22%23fff%22%20stroke-width%3D%221.5%22%20opacity%3D%22.6%22%2" +
                                    "F%3E%3Cellipse%20cx%3D%22170%22%20cy%3D%22210%22%20rx%3D%2220%22%20ry%3D%2232%22%20fill%3D%22none%22%20stroke%3D%22%233d8e95%22%20stroke-width%3D%222%22%20opacity%3D%22" +
                                    ".8%22%2F%3E%3Cellipse%20cx%3D%22170%22%20cy%3D%22210%22%20rx%3D%2216%22%20ry%3D%2226%22%20fill%3D%22url%28%23f%29%22%20stroke%3D%22%235e3f25%22%20stroke-width%3D%222.5%" +
                                    "22%2F%3E%3Cellipse%20cx%3D%22170%22%20cy%3D%22210%22%20rx%3D%229%22%20ry%3D%2215%22%20fill%3D%22%2338210f%22%2F%3E%3Cpath%20d%3D%22M190%20152q70-4%20150%200a45%2068%200" +
                                    "%200%201%2010%2023q-90-7-160%200Z%22%20fill%3D%22%23fff%22%20opacity%3D%22.55%22%2F%3E%3Cpath%20d%3D%22M192%20165q68-4%20138%200%22%20fill%3D%22none%22%20stroke%3D%22%2" +
                                    "3fff%22%20stroke-width%3D%221.5%22%20opacity%3D%22.7%22%2F%3E%3Cpath%20d%3D%22M200%20230q70%204%20140%200%22%20fill%3D%22none%22%20stroke%3D%22%23fff%22%20stroke-width%" +
                                    "3D%222%22%20opacity%3D%22.5%22%2F%3E%3Cpath%20d%3D%22M180%20200q75-2%20155%200%22%20fill%3D%22none%22%20stroke%3D%22%23fff%22%20stroke-width%3D%221.2%22%20opacity%3D%22" +
                                    ".6%22%2F%3E%3Cpath%20d%3D%22M105%20285h302v130c0%205-4%209-10%209H115c-6%200-10-4-10-9Z%22%20fill%3D%22url%28%23g%29%22%20stroke%3D%22%23703e0f%22%20stroke-width%3D%223" +
                                    ".5%22%20stroke-linejoin%3D%22round%22%2F%3E%3Cpath%20d%3D%22M105%20285h302l-15%2030H120Z%22%20fill%3D%22url%28%23c%29%22%20stroke%3D%22%23703e0f%22%20stroke-width%3D%22" +
                                    "3.5%22%20stroke-linejoin%3D%22round%22%2F%3E%3Cpath%20stroke%3D%22%23fff%22%20stroke-width%3D%222%22%20opacity%3D%22.35%22%20d%3D%22M106%20285h300%22%2F%3E%3Cpath%20str" +
                                    "oke%3D%22%238c4d11%22%20stroke-width%3D%222.5%22%20d%3D%22M120%20315h272%22%2F%3E%3Ctext%20x%3D%22220%22%20y%3D%22380%22%20fill%3D%22%23fff%22%20font-family%3D%22Arial%" +
                                    "2C%20Helvetica%2C%20sans-serif%22%20font-size%3D%2250%22%20font-weight%3D%22700%22%20text-anchor%3D%22middle%22%3EFolien%3C%2Ftext%3E%3Cg%20filter%3D%22url%28%23h%29%22" +
                                    "%3E%3Ccircle%20cx%3D%22345%22%20cy%3D%22360%22%20r%3D%2238%22%20fill%3D%22%23fff%22%2F%3E%3Ccircle%20cx%3D%22345%22%20cy%3D%22360%22%20r%3D%2232%22%20fill%3D%22url%28%2" +
                                    "3i%29%22%2F%3E%3Cpath%20d%3D%22m330%20360%2010%2010%2022-22%22%20fill%3D%22none%22%20stroke%3D%22%23fff%22%20stroke-width%3D%226.5%22%20stroke-linecap%3D%22round%22%20s" +
                                    "troke-linejoin%3D%22round%22%2F%3E%3C%2Fg%3E%3C%2Fg%3E%3C%2Fsvg%3E";
    
}