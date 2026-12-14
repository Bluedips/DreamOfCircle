using System;
using System.Collections.Generic;

public enum Passive { Copy, Weight, Needle, Mirror, Magnet, Dense, Spring, Lens, Pulse, Wheel,
    Rear, Cross, Broad, Frost, Chain, Finish, First, Royal, Roll, Guard, Clear, Slow, Last, Book, Plate, Drain, Blast, Flask, Coupon, Swift }

public sealed class InkCollection
{
    public static readonly (string Name,string Effect,string Icon)[] Catalog = {
        ("먹지", "투사체 수 ×2  /  한 발 피해 ×0.67", "11111/10001/10111/10101/11101/00111"),
        ("황동 펜촉", "투사체 +1  /  이동 속도 -20%", "00100/01110/11011/11011/10001/11111"),
        ("송곳", "적 하나를 관통해 다음 적까지 공격", "00001/00011/00110/01100/11000/10000"),
        ("반사 필름", "벽에 맞은 탄이 한 번 튕김", "00001/00111/01001/10001/01001/00111"),
        ("자석 클립", "탄이 가까운 적을 향해 휘어짐", "10001/10001/11011/11011/10001/01110"),
        ("농축 잉크", "기본 피해 +2  /  발사 간격 +25%", "00100/00100/01110/11111/11111/01110"),
        ("태엽", "발사 간격 -25%  /  탄속 -15%", "01110/10001/10101/10111/10000/01111"),
        ("집광 렌즈", "탄 퍼짐 절반  /  탄속 +25%", "01100/10010/10010/01100/00010/00001"),
        ("삼색 볼펜", "세 번째 공격마다 모든 탄의 피해 ×2", "10101/10101/10101/10101/10101/00100"),
        ("바퀴 도장", "전투 중 구르면 사방으로 탄 발사", "01110/10101/11111/10101/01110/00100"),
        ("양끝 연필", "공격할 때 뒤로 한 발 추가", "00100/01110/00100/00100/01110/00100"),
        ("직각자", "공격할 때 양옆으로 한 발씩 추가", "00100/00100/11111/00100/00100/00100"),
        ("형광펜", "탄 반경 +4  /  탄속 -20%", "01111/01111/01111/01110/11100/11000"),
        ("수정액", "명중한 적의 이동 속도 1초간 절반", "10101/01110/11111/01110/10101/00100"),
        ("연결 고리", "명중 시 주변 다른 적 하나에 피해 2", "01100/10010/10110/01101/01001/00110"),
        ("빨간 펜", "남은 체력 25% 이하인 적에게 피해 ×2", "00011/00111/01110/11100/11000/11111"),
        ("첫 장", "체력이 가득 찬 적에게 첫 타격 피해 ×2", "11110/10011/10101/10101/10101/11111"),
        ("왕실 인장", "보스에게 발당 피해 +2", "10101/11111/01110/00100/01110/11111"),
        ("고무 밴드", "구르기 대기 시간 30% 감소", "01110/10001/10001/10001/10001/01110"),
        ("코팅지", "피격 후 무적 시간 +0.6초", "11111/10101/10001/10001/01110/00100"),
        ("먼지솔", "구를 때 주변 적 탄환 제거", "00100/00100/01110/11111/10101/10101"),
        ("모래시계", "적 탄환 속도 20% 감소", "11111/01010/00100/01010/01110/11111"),
        ("마지막 심", "하트가 1개 남으면 기본 피해 +4", "01010/11111/11111/01110/00100/00000"),
        ("두꺼운 노트", "최대 하트 +2  /  이동 속도 -10%", "11111/11001/11001/11001/11111/01111"),
        ("철제 표지", "획득 시와 보스 처치 시 갑옷 +1", "01110/11011/11111/11111/01110/00100"),
        ("흡수지", "적 8마리 처치마다 하트 1개 회복", "00100/01110/00100/00000/11111/11111"),
        ("화약 잉크", "폭탄 +2  /  폭탄 피해 두 배", "00101/00010/01110/11111/11111/01110"),
        ("대용량 병", "강화 잉크 +2  /  강화 지속 시간 두 배", "01110/01010/10001/11111/11111/11111"),
        ("할인권", "상점 전 상품 40% 할인 (반올림)", "11111/10101/01010/10101/11111/00000"),
        ("깃펜", "이동 속도 +30%  /  탄 퍼짐 +30%", "00011/00111/01101/01110/01100/10000")
    };
    readonly List<Passive> deck = new List<Passive>();
    readonly List<Passive> owned = new List<Passive>();
    public IReadOnlyList<Passive> Owned => owned;

    public void Reset(Random rng){
        owned.Clear();
        deck.Clear();
        foreach(Passive item in Enum.GetValues(typeof(Passive))){
            deck.Insert(rng.Next(deck.Count+1),item);
        }
    }
    public Passive Draw(){
        int last=deck.Count-1;
        var item=deck[last];
        deck.RemoveAt(last);
        return item;
    }
    public bool Has(Passive item)=>owned.Contains(item);
    public bool Take(Passive item){
        if(Has(item))return false;
        owned.Add(item);
        return true;
    }
    public int Count(int basis)=>(basis+(Has(Passive.Weight)?1:0))*(Has(Passive.Copy)?2:1);
    public int Damage(int basis){
        int total=basis+(Has(Passive.Dense)?2:0);
        return Has(Passive.Copy)?Math.Max(1,(total*2+1)/3):total;
    }
    public float Move=>86f*(Has(Passive.Weight)?.8f:1f)*(Has(Passive.Book)?.9f:1f)*(Has(Passive.Swift)?1.3f:1f);
    public float RollDelay=>Has(Passive.Roll)?.504f:.72f;
    public int ShopPrice(int basePrice)=>Has(Passive.Coupon)?(basePrice*3+2)/5:basePrice;
    public int Price=>ShopPrice(15);
    public float Interval=>(Has(Passive.Dense)?1.25f:1f)*(Has(Passive.Spring)?.75f:1f);
    public float Speed=>(Has(Passive.Broad)?.8f:1f)*(Has(Passive.Lens)?1.25f:1f)*(Has(Passive.Spring)?.85f:1f);
    public float Spread=>(Has(Passive.Lens)?.5f:1f)*(Has(Passive.Swift)?1.3f:1f);
}
