using System;
using System.Collections.Generic;
using System.Linq;
namespace FieldPack {
public class Item {
 public static readonly string[] Names=new string[]{"可乐","卫生纸","小背包","中背包","大背包","垃圾桶","超级可怕的胡萝卜","玻璃展示柜","烤熟的超级可怕的胡萝卜","老式留声机","黄铜星象仪","蓝瘦香菇","胡萝卜","雪花水晶球","金属机器人玩具","绝击的ac","塞雷卡的怀表","花盆","水壶","巧克力","薯片","迪铺西克玩具","幸运饼干","未开封的泡面","红豆面包","饭团","寿司卷","阿鸡拉相框","薯条","汉堡","圣诞树","圣诞帽","圣诞之星","睡衣躲藏者相框","土豆","洋葱","冰箱 / 微波炉","熟胡萝卜","熟土豆","熟洋葱","烤饭团","烤寿司卷","牛奶","苹果","香蕉","鸡蛋","玉米","恐怖香蕉","生牛排","煎牛排","奶油蛋糕","爆米花","水果圣代","章鱼烧","抹茶拿铁","黄油","草莓","煎蛋","草莓煎蛋","草莓牛奶","鸡布蛋丁","黄油炒蛋","蛋包饭","香煎土豆饼","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","空白手办底座"};
 public static readonly int[] Buy=new int[]{200,0,3000,5000,8000,0,1000,0,0,0,0,0,100,0,0,0,0,0,0,300,125,0,168,49,216,130,367,0,750,600,0,0,0,0,94,75,0,150,136,106,160,500,431,360,300,201,109,863,650,700,500,107,450,460,470,500,168,188,560,480,388,328,588,368,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0};
 public static readonly int[] Prices=new int[]{200,300,1500,1500,1500,1500,1000,0,1000,1600,1000,10000,100,1225,450,750,1200,250,250,300,125,10000,168,49,216,130,367,3500,750,600,750,630,730,10310,94,75,0,150,136,106,160,500,431,360,300,201,109,863,650,700,500,107,450,460,470,500,168,188,560,480,388,328,588,368,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,1500};
 public static readonly int[] BaseW=new int[]{1,1,2,2,2,2,1,2,1,2,2,1,1,2,1,1,1,2,2,1,1,1,1,1,1,1,2,3,1,2,3,2,1,3,1,1,1,1,1,1,1,2,1,1,2,1,1,4,2,2,2,1,1,2,1,1,1,1,2,1,1,2,2,2,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1};
 public static readonly int[] BaseH=new int[]{1,1,2,2,3,2,3,2,3,3,2,1,1,2,1,1,1,2,1,1,1,1,1,1,1,1,1,3,1,2,2,2,1,3,1,1,1,1,1,1,1,1,2,1,1,1,1,1,2,2,2,1,1,1,2,1,1,1,1,2,1,1,2,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1};
 public static readonly string[] Descriptions=new string[]{"好喝","干嘛。。","装备后可收纳物品","装备后可收纳物品","装备后可收纳物品","装备后可收纳物品","根本没有这样的胡萝卜（哭）","双层透明玻璃展示柜","杂鱼~杂鱼植物，现在谁才是老大啊~","雷。。雷。。","","deepseek让我把它做成彩色","普通的胡萝卜","圣诞节快乐！","哔哔，机器人","本mod免费，如果花钱了说明你被骗了","等等，赛什么？","可以种植物","可以浇水","超古雷土","在袋子里会隐形","这么大！那么肥","哦卖糕的！是拆腻子食物！","未开封的泡是商标名字","不要乱扔","便利店里卖的这个到底怎么开阿","要不还是叫寿司饼吧","鸡你太美","一包香脆脆薯条","vivo","圣诞节快乐！","圣诞节快乐！","10秒无敌","躲在两石中间呢！","一个土豆","一个洋葱","厨房家电","烤熟了的胡萝卜","烤熟了的土豆","烤熟了的紫苹果","这饭团的包装到底怎么撕啊！","烤好的寿司饼","是真的牛奶！真的只是牛奶！","咬一口就变贵了","曾经在某款游戏干过电诈","小鸡问妈妈它们是怎么来的，很显然它们得到了答案","好像能吃","骗人的吧。。","可以用来挑拨离间一只猫一只老鼠一只狗","可以吃了","带来好运？","正好这游戏有影院这个地图","注定伟大","下一次购买鱼类价格为0","暴雪，","对的，就是你想的那样","100%不包含蚯蚓","制作难度真的很“煎蛋”","鸡蛋怀疑蛋生，让草莓怀疑莓生。","和美乃滋没有关联","等等！？蛋丁？！","不是本游戏炒蛋","吃起来像蛋包饭","真的很香，因为两面都要煎","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","空白的手办底座。左键使用可以把当前的主角做成迷你手办。"};
  public static readonly string[] UseTexts=new string[]{"冰的要好喝一些。","擦干净吧...",null,null,null,null,"骗人的吧。。",null,"喉咙太小了，吞不进去...","我不认识这个","巴..巴..的雷达~","闻起来蓝受！不想吃。","脆！","","支持下“深海研究所”吧！","感谢游玩此模组","","","","好吃","你把薯片放到一包空气里，现在你得到一包滚木了","这个可不能吃","","泡好了才能吃","吃完了，真可惜，要是能复制就好了","加热一下吃就好了","要是能加热一下就好了","鸡你太美","好吃！","","","","这个模组是2026圣诞节制作的","中大奖了","烹饪一下再吃吧","烹饪一下再吃吧",null,"好吃好吃~","好吃好吃~","好吃好吃~","好吃好吃！","好吃","真的只是牛奶啊（失望）","很甜，","好吃","魂心+1","（有5%概率得到一块价格为500Pt“黄油”）","呜呜呜。。","（不消耗）煎熟了才能吃","好撑！","（接下来的五个搜索容器都至少拥有一个金色物品）","（20%概率获得黄油）","接下来5个搜索容器的白色物品替换为随机蓝色物品","已打折（购买一次后恢复）","在角色面前生成3个随机紫色以上品质的物品","和圣诞帽一样，可以戴在头上","莓开眼笑！接下来1个搜索容器里的白色物品会变成随机蓝色物品。","日理万机！下一个搜索容器至少有1件金色物品。","甜咸双修！接下来3个搜索容器的白色物品都会变蓝，而且下一个容器保底1件金色物品。","莓问题！接下来3个搜索容器，各保底1件紫色或更高品质的物品。","Q弹加量！接下来3个搜索容器都会各多翻出1件物品。","黄油给你加油！35%概率得到一块可以戴在头上的黄油。","切开有惊喜！1件随机紫色或更高品质的物品立刻出现在你面前。","两面都金黄！接下来2个搜索容器都至少有1件金色物品。",null,null,null,null,null,null,null,null,null,null,null,null,null,null,null,null,null,null,null,null,null,null,null,null,null,null,null,null,null,null,null,null,null,null,null,null};
 public static readonly string[] Kinds=new string[]{"食物","","","","","","食物","","食物","古董摆件","古董摆件","食物","食物","节日物品","玩具","恶搞彩蛋","恶搞菜单","园艺用品","园艺用品","食物","食物","玩具","食物","食物","食物","食物","食物","恶搞彩蛋","食物","食物","节日物品","节日物品","节日物品","恶搞彩蛋","食物","食物","","食物","食物","食物","食物","食物","食物","食物","食物","食物","食物","食物","料理","料理","料理","料理","料理","料理","料理","食物","食物","料理","料理","料理","料理","料理","料理","料理","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","收藏品"};
  public static readonly string[] Qualities=new string[]{"白色","白色","","","","","红色","","红色","红色","红色","彩色","白色","红色","紫色","金色","红色","蓝色","蓝色","蓝色","白色","彩色","白色","白色","蓝色","白色","蓝色","金色","金色","金色","金色","紫色","红色","彩色","白色","白色","","蓝色","蓝色","蓝色","蓝色","紫色","紫色","紫色","紫色","蓝色","白色","紫色","紫色","紫色","金色","白色","金色","金色","金色","金色","蓝色","蓝色","金色","金色","紫色","紫色","金色","紫色","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","","金色"};
  public static readonly bool[] UseKept=new bool[]{false,false,false,false,false,false,true,false,true,true,true,true,false,true,true,true,true,false,true,false,false,true,false,true,false,true,true,true,false,false,false,true,true,true,true,true,false,false,false,false,false,false,false,false,false,false,false,true,true,false,false,false,false,false,false,true,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,false,true};
 public int id,x,y; public bool rot,hidden,found; public Grid inside; public float moisture=-1; public bool planted; public string uid;
 public Item(){}
 public Item(int n){id=n;if(n>=2&&n<=5)inside=new Grid(new[]{0,0,3,4,4,5}[n],new[]{0,0,4,5,6,8}[n]);if(n==17)moisture=100;}
 public int W=>rot?BaseH[id]:BaseW[id];
 public int H=>rot?BaseW[id]:BaseH[id];
 public int Price=>Prices[id];
 public bool IsFood=>Kinds[id]=="食物";
 public bool IsFridgeFood=>Kinds[id]=="食物"||Kinds[id]=="料理";
 public static bool IsFoodId(int id)=>id>=0&&id<Kinds.Length&&Kinds[id]=="食物";
 public static bool IsShopFoodId(int id)=>id>=0&&id<Kinds.Length&&(Kinds[id]=="食物"||Kinds[id]=="料理");
 public bool IsBackpack=>id>=2&&id<=4;
 public static int HeatSeconds(int id)=>id==6?10:id==12?18:id==34?25:id==35?22:id==25?15:id==26?16:id==46?15:0;
 public static int HeatResult(int id)=>id==6?8:id==12?37:id==34?38:id==35?39:id==25?40:id==26?41:id==46?51:0;
 public bool Contains(Grid g)=>inside!=null&&(inside==g||inside.items.Any(i=>i.Contains(g)));
}
public class Grid {
 public int w,h; public List<Item> items=new List<Item>();
 public Grid(){}
 public Grid(int a,int b){w=a;h=b;}
 public bool Fits(Item i,int x,int y){
 return !i.Contains(this)&&x>=0&&y>=0&&x+i.W<=w&&y+i.H<=h&&!items.Any(j=>j!=i&&x<j.x+j.W&&x+i.W>j.x&&y<j.y+j.H&&y+i.H>j.y);
 }
 public void Put(Item i,int x,int y){i.x=x;i.y=y;if(!items.Contains(i))items.Add(i);}
 public bool Pack(Item i){
 if(i.Contains(this)||items.Contains(i)||items.Sum(j=>j.W*j.H)+i.W*i.H>w*h)return false;
 var all=items.Concat(new[]{i}).OrderByDescending(j=>j.W*j.H).ToArray();
 var copy=all.Select(j=>new Item{ id=j.id,rot=j.rot }).ToArray();
 if(!Arrange(copy,0,0,new HashSet<ulong>()))return false;
 for(int k=0;k<all.Length;k++){all[k].rot=copy[k].rot;Put(all[k],copy[k].x,copy[k].y);}return true;
 }
 bool Arrange(Item[] a,int k,ulong used,HashSet<ulong> seen){
 if(k==a.Length)return true;
 if(!seen.Add(used))return false;
 var i=a[k];int turns=i.W==i.H?1:2;
 for(int t=0;t<turns;t++,i.rot=!i.rot)
 for(int y=0;y<=h-i.H;y++)for(int x=0;x<=w-i.W;x++){
 ulong bits=0;for(int r=0;r<i.H;r++)bits|=((1UL<<i.W)-1)<<((y+r)*w+x);
 if((bits&used)!=0)continue;i.x=x;i.y=y;
 if(Arrange(a,k+1,used|bits,seen))return true;
 }return false;
 }
}
public class HomeDrop {
 public Item item; public float x,y,z;
}
public class State {
 public Grid pocket=new Grid(1,5),hand=new Grid(1,1),gear=new Grid(1,1);
 public Grid displayUpper=new Grid(3,3),displayLower=new Grid(3,3);
 public Grid fridge=new Grid(5,5);public Item heating;public float heatLeft,heatDuration;public bool heatingActive;public bool hatWorn,musicMuted,figurineActive;
 public List<HomeDrop> homeDrops=new List<HomeDrop>();
 public List<FishInstance> aquariumFish=new List<FishInstance>();
 // Two fixed-position miniature display slots inside the aquarium. Each holds
 // one complete item object independent of its backpack footprint.
 public Item tankDisplayA,tankDisplayB;
 public int goldBlessCount,blueBlessCount,purpleBlessCount,extraLootCount;public bool butterHatWorn,fishFreeNext;
 // Three-slot skillet. Slots and the finished output are real persistent Items;
 // master/known are persistent cookbook progress. Older saves simply miss them.
 public Item[] panSlots=new Item[3];public Item panOutput;public bool panCooking;public float panCookLeft,panCookDuration;public int panRecipe=-1;
 public List<int> panMastered=new List<int>(),panKnown=new List<int>();
 public Grid Bag=>gear.items.FirstOrDefault()?.inside;
}
}
