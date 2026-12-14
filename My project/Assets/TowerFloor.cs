using System;
using System.Collections.Generic;

public enum RoomKind { Combat, Shop, Treasure, Boss }

public sealed class TowerRoom
{
    public readonly int X, Y, Depth;
    public readonly TowerRoom[] Doors = new TowerRoom[4]; // North, east, south, west
    public RoomKind Kind;
    public bool Visited, Cleared;
    public int Offer = -1;
    public Passive[] Choices { get; private set; } = Array.Empty<Passive>();
    public int Selected { get; private set; } = -1;
    public bool Claimed => Kind==RoomKind.Treasure && Selected>=0;
    int soldMask;
    public bool Sold(int index)=> (soldMask & (1<<index))!=0;

    public static readonly (string Name, string Effect, int Price)[] Supplies={
        ("회복 잉크","회복 잉크 1병 추가  ·  1번으로 사용",8),
        ("폭탄","폭탄 1개 추가  ·  2번으로 사용",10),
        ("갑옷","갑옷 1개 즉시 장착",12)
    };
    public static int SupplyPrice(int slot,InkCollection items){
        return items.ShopPrice(Supplies[slot].Price);
    }
    public bool BuySupply(int slot,InkCollection items,ref int gold,ref int heal,ref int bombs,ref int armor){
        if(Kind!=RoomKind.Shop||slot<0||slot>=Supplies.Length)return false;
        int cost=SupplyPrice(slot,items);
        if(gold<cost)return false;
        gold-=cost;
        if(slot==0)heal++;
        else if(slot==1)bombs++;
        else armor++;
        return true;
    }

    public void Deal(InkCollection items){
        if(Choices.Length!=0)return;
        int count=Kind==RoomKind.Shop||Kind==RoomKind.Treasure?3:0;
        if(count==0)return;
        Choices=new Passive[count];
        for(int i=0;i<count;i++)Choices[i]=items.Draw();
    }

    public bool Choose(int index,InkCollection items,ref int gold){
        if(Claimed||index<0||index>=Choices.Length||Sold(index))return false;
        int price=Kind==RoomKind.Shop?items.Price:0;
        if(gold<price||!items.Take(Choices[index]))return false;
        gold-=price;
        if(Kind==RoomKind.Shop)soldMask|=1<<index;
        else Selected=index;
        return true;
    }

    public TowerRoom(int x, int y, int depth)
    {
        X = x;
        Y = y;
        Depth = depth;
    }

    public bool NeedsCombat => !Cleared && (Kind == RoomKind.Combat || Kind == RoomKind.Boss);
}

public sealed class TowerFloor
{
    public readonly List<TowerRoom> Rooms = new List<TowerRoom>();
    readonly TowerRoom[,] grid = new TowerRoom[5,5];
    static readonly int[] dx = {0,1,0,-1}, dy = {-1,0,1,0};

    static void Connect(TowerRoom a, int d, TowerRoom b)
    {
        a.Doors[d] = b;
        b.Doors[(d+2)%4] = a;
    }

    public TowerFloor(Random rng)
    {
        int count = rng.Next(10,16);
        Rooms.Add(grid[2,2] = new TowerRoom(2,2,0));
        var frontier = new List<(TowerRoom from, int direction)>();
        while (Rooms.Count < count)
        {
            frontier.Clear();
            foreach (var room in Rooms)
            for (int d=0; d<4; d++)
            {
                int x=room.X+dx[d], y=room.Y+dy[d];
                if (x>=0 && y>=0 && x<5 && y<5 && grid[x,y]==null)
                    frontier.Add((room,d));
            }
            var choice = frontier[rng.Next(frontier.Count)];
            var parent = choice.from;
            int dir = choice.direction;
            var child = new TowerRoom(parent.X+dx[dir],parent.Y+dy[dir],parent.Depth+1);
            Rooms.Add(grid[child.X,child.Y] = child);
            Connect(parent,dir,child);
        }

        // A deepest leaf keeps the boss optional until the player chooses to enter.
        var candidates = new List<TowerRoom>(Rooms);
        candidates.RemoveAt(0);
        int depth = 0;
        foreach (var room in candidates) depth = Math.Max(depth,room.Depth);
        var leaves = candidates.FindAll(r => r.Depth==depth);
        var boss = leaves[rng.Next(leaves.Count)];
        boss.Kind = RoomKind.Boss;
        candidates.Remove(boss);
        int shop = rng.Next(candidates.Count);
        candidates[shop].Kind = RoomKind.Shop;
        candidates.RemoveAt(shop);
        candidates[rng.Next(candidates.Count)].Kind = RoomKind.Treasure;

        // Add shortcuts without reducing the distance to the boss.
        foreach (var room in Rooms)
        for (int d=1; d<=2; d++)
        {
            int x=room.X+dx[d], y=room.Y+dy[d];
            if (x>=5 || y>=5 || room==boss || room.Doors[d]!=null) continue;
            var other = grid[x,y];
            if (other!=null && other!=boss && Math.Abs(room.Depth-other.Depth)==1 && rng.Next(3)==0)
                Connect(room,d,other);
        }
    }
}

